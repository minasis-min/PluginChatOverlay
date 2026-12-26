using System.Reflection;
using System.Reflection.Emit;
using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin.Services;
using PluginChatOverlay;

internal static class CaptureBoundaryChecks
{
    public static void Run()
    {
        var chat = DispatchProxy.Create<IChatGui, ServiceProxy>();
        var framework = DispatchProxy.Create<IFramework, ServiceProxy>();
        ((ServiceProxy)framework).Result = (method, _) => method.Name == "get_IsInFrameworkUpdateThread" ? true : null;
        var log = DispatchProxy.Create<IPluginLog, ServiceProxy>();
        var enabled = false;
        var history = new History();
        using var capture = new ChatCapture(chat, framework, log, history, () => enabled);
        Check(capture.Compatible, "capture boundary tests use pinned installed Dalamud with fake host services");
        var message = DispatchProxy.Create<IHandleableChatMessage, ServiceProxy>();
        var reads = 0;
        ((ServiceProxy)message).Result = (method, _) =>
        {
            reads++;
            if (method.Name == "get_LogKind") return XivChatType.Echo;
            if (method.Name == "get_IsHandled") return false;
            throw new Exception("unexpected message access: " + method.Name);
        };
        var check = typeof(ChatCapture).GetMethod("Check", BindingFlags.Instance | BindingFlags.NonPublic)!
            .CreateDelegate<Action<IHandleableChatMessage>>(capture);
        check(message); // Warm the delegate before measuring.
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) check(message);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(reads == 0 && capture.QueueMatches == 0 && capture.Passed == 0 && allocated < 100000,
            "disabled capture skips message processing and stack-trace allocation (1000 fake-host calls)");
        enabled = true; check(message);
        Check(capture.Passed == 1 && capture.Failures == 0 && reads == 0,
            "unproven direct callbacks read no message and preserve vanilla output");
        var removed = new List<string>();
        ((ServiceProxy)chat).Result = (method, _) =>
        {
            if (method.Name.StartsWith("remove_"))
            {
                removed.Add(method.Name);
                if (method.Name == "remove_CheckMessageHandled") throw new IOException("first unsubscribe failed");
            }
            return null;
        };
        capture.Dispose(); capture.Dispose();
        Check(removed.SequenceEqual(["remove_CheckMessageHandled"]),
            "capture disposal releases its sole subscription and is idempotent");
        var partialRemovals = new List<string>();
        ((ServiceProxy)chat).Result = (method, _) =>
        {
            if (method.Name == "add_CheckMessageHandled") throw new IOException("subscription failed");
            if (method.Name.StartsWith("remove_"))
            {
                partialRemovals.Add(method.Name);
                if (method.Name == "remove_CheckMessageHandled") throw new IOException("first rollback failed");
            }
            return null;
        };
        using var partial = new ChatCapture(chat, framework, log, new History(), () => true);
        Check(!partial.Compatible && partialRemovals.Count == 1,
            "partial chat initialization attempts rollback even if unsubscribe throws");
        using var module = Mono.Cecil.ModuleDefinition.ReadModule(typeof(ChatCapture).Assembly.Location);
        var captureType = module.Types.Single(t => t.FullName == typeof(ChatCapture).FullName);
        var calls = captureType.Methods.Where(m => m.HasBody).SelectMany(m => m.Body.Instructions)
            .Select(i => i.Operand).OfType<Mono.Cecil.MethodReference>().ToArray();
        Check(!captureType.Fields.Any(f => f.Name == "pending")
            && !calls.Any(c => c.Name is "add_ChatMessageHandled" or "add_ChatMessageUnhandled"
                || c.DeclaringType.Name == "History" && c.Name == "Replace"),
            "capture has no cross-message pending ID or final-event history replacement path");
        var handlers = new Dictionary<string, Delegate>();
        var isolatedChat = DispatchProxy.Create<IChatGui, ServiceProxy>();
        ((ServiceProxy)isolatedChat).Result = (method, arguments) =>
        {
            if (method.Name.StartsWith("add_")) handlers[method.Name[4..]] = (Delegate)arguments![0]!;
            if (method.Name.StartsWith("remove_")) handlers.Remove(method.Name[7..]);
            return null;
        };
        var isolatedHistory = new History();
        using var isolatedCapture = new ChatCapture(isolatedChat, framework, log, isolatedHistory, () => true);
        var binding = BindingFlags.Static | BindingFlags.NonPublic;
        typeof(ChatCapture).GetField("origin", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(isolatedCapture,
            new QueueOrigin(typeof(CaptureCallProbe).GetMethod("Detour", binding)!, typeof(CaptureCallProbe).GetMethod("UpdateQueue", binding)!));
        var body = "message A"; var handled = false;
        var eventMessage = DispatchProxy.Create<IHandleableChatMessage, ServiceProxy>();
        ((ServiceProxy)eventMessage).Result = (method, _) => method.Name switch
        {
            "get_LogKind" => XivChatType.Say,
            "get_SourceKind" or "get_TargetKind" => default(XivChatRelationKind),
            "get_Timestamp" => 0,
            "get_Sender" => new Dalamud.Game.Text.SeStringHandling.SeString(),
            "get_Message" => new Dalamud.Game.Text.SeStringHandling.SeString(new Dalamud.Game.Text.SeStringHandling.Payloads.TextPayload(body)),
            "get_IsHandled" => handled,
            "PreventOriginal" => null,
            _ => throw new Exception(method.Name),
        };
        CaptureCallProbe.Call(() => ((IChatGui.OnHandleableChatMessageDelegate)handlers["CheckMessageHandled"])(eventMessage));
        // Host throws after capture A and skips final callbacks. B is hidden before Check.
        body = "message B"; handled = true;
        CaptureCallProbe.Call(() => { if (handlers.TryGetValue("ChatMessageHandled", out var final)) final.DynamicInvoke(eventMessage); });
        Check(isolatedHistory.Snapshot().Single().Plain == "message A" && isolatedCapture.Captured == 1,
            "skipped final event for A followed by early-hidden B never replaces A or captures B");
        isolatedCapture.Dispose();
        Check(handlers.Count == 0, "unload removes the chat handler before reconnect");
        Check(ChatCompatibility.MatchesFingerprints(ChatCompatibility.DetourFingerprint, ChatCompatibility.QueueFingerprint)
            && ChatCompatibility.Diagnose(ChatCompatibility.DetourFingerprint, ChatCompatibility.QueueFingerprint) == "互換性あり"
            && !ChatCompatibility.MatchesFingerprints("changed", ChatCompatibility.QueueFingerprint),
            "concurrent queue requires the audited message detour");

        ContractVariants();
        var notifications = new History();
        var source = ChatCallOrigin.Plugin;
        enabled = true;
        using var reconnect = new ChatCapture(isolatedChat, framework, log, notifications, () => enabled, () => source);
        var receive = (IChatGui.OnHandleableChatMessageDelegate)handlers["CheckMessageHandled"];
        var link = new DalamudLinkPayload();
        typeof(DalamudLinkPayload).GetProperty("Plugin")!.SetValue(link, "Dalamud");
        typeof(DalamudLinkPayload).GetProperty("CommandId")!.SetValue(link, 1u);
        var notice = new SeString(new TextPayload("更新: "), link, new TextPayload("[Open plugin changelogs]"), RawPayload.LinkTerminator);
        var kind = XivChatType.SystemMessage;
        var prevented = 0;
        object? Prevent() { handled = true; prevented++; return null; }
        ((ServiceProxy)eventMessage).Result = (method, _) => method.Name switch
        {
            "get_LogKind" => kind,
            "get_SourceKind" or "get_TargetKind" => default(XivChatRelationKind),
            "get_Timestamp" => 0,
            "get_Sender" => new SeString(),
            "get_Message" => notice,
            "get_IsHandled" => handled,
            "PreventOriginal" => Prevent(),
            _ => throw new Exception(method.Name)
        };
        handled = false;
        receive(eventMessage);
        receive(eventMessage);
        var first = notifications.Snapshot().Single();
        Check(prevented == 1 && first.Origin == ChatRecordOrigin.Plugin && first.Body.SequenceEqual(notice.Encode())
            && SeString.Parse(first.Body).Payloads.OfType<DalamudLinkPayload>().Single().CommandId == 1,
            "changelog link survives migration once even if the handled event is presented again");
        foreach (var line in new[] { "NoTankYou は v7.4.5.6 に更新されました。", "》 Splatoon updated to v3.9.3.1.",
            "Developer Mode is enabled. [Learn more here]", "[Example] Warning", "[Example] Error", "unknown format" })
        {
            handled = false;
            notice = new SeString(new TextPayload(line));
            receive(eventMessage);
            Check(handled && notifications.Snapshot().Count(r => r.Plain == line) == 1,
                "queued message retained exactly once: " + line);
        }
        handled = false;
        source = ChatCallOrigin.Unknown;
        receive(eventMessage);
        source = ChatCallOrigin.Game;
        receive(eventMessage);
        notice = new SeString(new TextPayload("NoTankYou は v7.4.5.6 に更新されました。"));
        kind = XivChatType.Say;
        receive(eventMessage);
        kind = XivChatType.SystemMessage;
        receive(eventMessage);
        source = ChatCallOrigin.Plugin;
        enabled = false;
        receive(eventMessage);
        Check(!handled && prevented == 7 && notifications.Snapshot().Length == 7 && reconnect.Failures == 0,
            "unknown origin, native system, player lookalikes and disabled separation preserve originals");
        enabled = true;
        ((ServiceProxy)eventMessage).Result = (method, _) => method.Name == "get_IsHandled" ? false :
            method.Name == "PreventOriginal" ? Prevent() : throw new IOException("copy failed");
        receive(eventMessage);
        Check(prevented == 7 && reconnect.Failures == 1 && notifications.Snapshot().Length == 7,
            "copy failure leaves the original visible");
    }
    private static void ContractVariants()
    {
        string Shape(int variant)
        {
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Fixture"), AssemblyBuilderAccess.Run);
            var type = assembly.DefineDynamicModule("test").DefineType("TestQueue");
            var queue = (variant == 2 ? typeof(System.Collections.Concurrent.ConcurrentQueue<>) : typeof(Queue<>))
                .MakeGenericType(variant == 3 ? typeof(string) : typeof(XivChatEntry));
            var field = type.DefineField("queue", queue, FieldAttributes.Public);
            var method = type.DefineMethod("UpdateQueue", MethodAttributes.Public, typeof(void),
                variant == 4 ? new[] { typeof(int) } : Type.EmptyTypes);
            var il = method.GetILGenerator();
            bool compact = variant != 0;
            if (compact) { il.DeclareLocal(typeof(long)); il.Emit(OpCodes.Nop); }
            var local = il.DeclareLocal(typeof(int));
            var skip = il.DefineLabel();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, field);
            il.Emit(OpCodes.Callvirt, queue.GetProperty("Count")!.GetMethod!);
            il.Emit(compact ? OpCodes.Brfalse_S : OpCodes.Brfalse, skip);
            if (compact) il.Emit(variant == 5 ? OpCodes.Ldc_I4_2 : OpCodes.Ldc_I4_1);
            else il.Emit(OpCodes.Ldc_I4, 1);
            if (compact) { il.Emit(OpCodes.Stloc_1); il.Emit(OpCodes.Ldloc_1); }
            else { il.Emit(OpCodes.Stloc, (short)local.LocalIndex); il.Emit(OpCodes.Ldloc, (short)local.LocalIndex); }
            il.Emit(OpCodes.Ldc_I4_3);
            var min = typeof(Math).GetMethod("Min", [typeof(int), typeof(int)])!;
            var max = typeof(Math).GetMethod("Max", [typeof(int), typeof(int)])!;
            il.Emit(OpCodes.Call, variant == 6 ? max : min);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Call, variant == 6 ? min : max);
            il.Emit(OpCodes.Pop);
            il.MarkLabel(skip);
            il.Emit(OpCodes.Ret);
            return MethodCompatibility.ChatContract(type.CreateType()!.GetMethod("UpdateQueue")!);
        }
        var baseline = Shape(0);
        Check(Shape(1) == baseline && Shape(2) == baseline, "encoding, nop, local renumbering and equivalent BCL queue tolerated");
        Check(Enumerable.Range(3,4).All(i => Shape(i) != baseline), "element, signature, argument and call order changes rejected");
    }

    private static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
}

internal static class CaptureCallProbe
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void Detour(Action callback) { callback(); GC.KeepAlive(callback); }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void UpdateQueue(Action callback) { Detour(callback); GC.KeepAlive(callback); }
    public static void Call(Action callback) => UpdateQueue(callback);
}
