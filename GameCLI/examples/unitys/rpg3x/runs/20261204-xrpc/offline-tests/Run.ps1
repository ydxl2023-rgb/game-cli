# Run with pwsh.exe -File ./Run.ps1. Compiles extracted production methods without Unity.
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$target = Join-Path $projectRoot 'client/LocalPackages/com.oathx.rpc/Runtime/XNetRpc.cs'
$source = [IO.File]::ReadAllText($target).Replace("`r`n", "`n")
$firstStart = $source.IndexOf('    public class XRpcMethod')
$firstEnd = $source.IndexOf('    public class XRpcClientMethod')
$first = $source.Substring($firstStart, $firstEnd - $firstStart)
$offlineStart = $source.IndexOf('        /// <summary>Offline handlers')
$offlineEnd = $source.IndexOf("        /// <summary>`n        /// register server protocol", $offlineStart)
$offline = $source.Substring($offlineStart, $offlineEnd - $offlineStart)
$shutdownStart = $source.IndexOf('        public static void Shutdown()')
$shutdownEnd = $source.IndexOf('#pragma warning restore', $shutdownStart)
$shutdown = $source.Substring($shutdownStart, $shutdownEnd - $shutdownStart)
$code = @'
using System;
using System.Collections.Generic;
using System.Reflection;
public class RpcOfflineCallLocal : Attribute {}
'@
$code += $first + 'public static class RpcUnderTest {' + $offline + $shutdown
$code += 'private static Dictionary<int, Session> sessions = new Dictionary<int, Session>();'
$code += 'private class Session {public void Close(){}}}'
$code += @'
public class Handler {
    public int value;
    public int thread;
    [RpcOfflineCallLocal] public void Ping(int next) {
        value = next;
        thread = Environment.CurrentManagedThreadId;
    }
    [RpcOfflineCallLocal] public void Fail() {throw new InvalidOperationException("handler failure");}
    [RpcOfflineCallLocal] private void Hidden() {}
    public void Unmarked() {}
}
public class Conflict {
    [RpcOfflineCallLocal] public void Added() {}
    [RpcOfflineCallLocal] public void Ping(int next) {}
}
public class Overload {
    [RpcOfflineCallLocal] public void Twice() {}
    [RpcOfflineCallLocal] public void Twice(int value) {}
}
public static class OfflineTest {
    static List<string> checks = new List<string>();
    static void Check(bool value, string name) {
        if (!value) throw new Exception("Failed: " + name);
        checks.Add(name);
    }
    static void Missing(string name, string description) {
        try {
            RpcUnderTest.CallOffline(name);
            throw new Exception("Expected missing method: " + name);
        } catch(MissingMethodException) {checks.Add(description);}
    }
    public static string[] Run() {
        var first = new Handler();
        var other = new Handler();
        RpcUnderTest.RegisterOffline(first);
        Check(RpcUnderTest.CallOffline("Ping", 17), "Registered handler reports success");
        Check(first.value == 17 && first.thread == Environment.CurrentManagedThreadId,
            "Arguments and calling thread preserved");
        Missing("Hidden", "Private attributed method excluded");
        Missing("Unmarked", "Public unmarked method excluded");
        Missing("ping", "Method names are ordinal and case sensitive");
        try {
            RpcUnderTest.RegisterOffline(new Conflict());
            throw new Exception("Expected conflict");
        } catch(InvalidOperationException) {checks.Add("Conflicting registration rejected");}
        Missing("Added", "Conflicting batch registration is atomic");
        try {
            RpcUnderTest.RegisterOffline(first);
            throw new Exception("Expected repeat rejection");
        } catch(InvalidOperationException) {checks.Add("Repeated owner registration rejected");}
        RpcUnderTest.UnregisterOffline(other);
        RpcUnderTest.CallOffline("Ping", 18);
        Check(first.value == 18, "Unregistering another owner preserves registrations");
        try {
            RpcUnderTest.CallOffline("Ping");
            throw new Exception("Expected parameter count mismatch");
        } catch(TargetParameterCountException) {checks.Add("Parameter count mismatch propagates");}
        try {
            RpcUnderTest.CallOffline("Ping", "invalid integer");
            throw new Exception("Expected parameter type mismatch");
        } catch(ArgumentException) {checks.Add("Parameter type mismatch propagates");}
        try {
            RpcUnderTest.CallOffline("Fail");
            throw new Exception("Expected handler failure");
        } catch(TargetInvocationException exception) {
            Check(exception.InnerException is InvalidOperationException
                && exception.InnerException.Message == "handler failure",
                "Handler failure preserves original inner exception through reflection");
        }
        RpcUnderTest.UnregisterOffline(first);
        Missing("Ping", "Unregister removes owned methods");
        try {
            RpcUnderTest.RegisterOffline(new Overload());
            throw new Exception("Expected overload conflict");
        } catch(InvalidOperationException) {checks.Add("Overloaded method names rejected");}
        Missing("Twice", "Overload conflict leaves no registration");
        RpcUnderTest.RegisterOffline(other);
        RpcUnderTest.Shutdown();
        Missing("Ping", "Shutdown removes offline registrations");
        RpcUnderTest.Shutdown();
        Missing("Ping", "Repeated Shutdown is safe and stays empty");
        return checks.ToArray();
    }
}
'@
Add-Type -TypeDefinition $code -Language CSharp
$checks = [OfflineTest]::Run()
$result = [ordered]@{
    status = 'passed'
    assertions = $checks.Count
    checks = $checks
    source = $target
    sourceSha256 = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash
    powershellVersion = $PSVersionTable.PSVersion.ToString()
    executedUtc = [DateTime]::UtcNow.ToString('O')
    scope = 'Extracted actual XRpcMethod, offline registration/call methods and Shutdown; minimal attribute/session stubs; no Unity execution.'
}
$json = $result | ConvertTo-Json -Depth 5
$json | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'result.json') -Encoding utf8
$json
