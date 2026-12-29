using System.Diagnostics;
using System.Security.Principal;
using G7Bridge.Core;
using System.ServiceProcess;
using System.Text.Json;

namespace G7Bridge.Windows;

internal sealed class ServiceConfiguration
{
    public string OwnerSid {get;set;}="";
    public string PreferredLocation {get;set;}="";
    public bool InputOnly {get;set;}=true;
    public int RumblePercent {get;set;}=100;
    // Null = the preset in BridgeSettings. The older GyroSmoothingMs key is ignored on purpose.
    public int? GyroReconstructionMs {get;set;}
    public double[]? GyroBias {get;set;}
    public double? GyroCountsPerDps {get;set;}
    public double? GyroAlignXDegrees {get;set;}
}

internal sealed class ServiceSnapshot
{
    public DateTimeOffset Updated {get;set;}
    public string Phase {get;set;}="Stopped";
    public string Attention {get;set;}="";
    public bool Connected {get;set;}
    public bool TelemetryFresh {get;set;}
    public long TelemetryPackets {get;set;}
    public bool VirtualController {get;set;}
    public long OutputReports {get;set;}
    public string OutputReport {get;set;}="";
    public string SourceReport {get;set;}="";
    public string HiddenInstance {get;set;}="";
    public byte? Battery {get;set;}
    public bool Charging {get;set;}
    public bool FullResolutionAxes {get;set;}
    public long FeedbackPackets {get;set;}
    public long RumbleUpdates {get;set;}
    public string Buttons {get;set;}="None";
    public string Axes {get;set;}="";
    public string Motion {get;set;}="";
    public string Location {get;set;}="";
    public bool SystemAccount {get;set;}
    public int SessionId {get;set;}
    public bool DeveloperMode {get;set;}
    public bool Paused {get;set;}
    public int RumblePercent {get;set;}=100;
    public int GyroReconstructionMs {get;set;}=(int)new BridgeSettings().GyroReconstructionMilliseconds;
    public GyroCalibrationStatus GyroCalibration {get;set;}=new();
    public PadInfo Pad {get;set;}=new();
    public PadButtons FastButtons {get;set;}
    public string[] Log {get;set;}=[];
}

internal static class ServiceFiles
{
    internal const string Name="G7InputBridge";
    internal static string DirectoryPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"G7InputBridge");
    internal static string StatusPath=>Path.Combine(DirectoryPath,"status.json");
    internal static string ConfigurationPath=>Path.Combine(DirectoryPath,"service.json");
    private static readonly object sync=new();
    private static readonly Queue<string> lines=new();
    private static long lastWrite;
    private static string lastPhase="";
    private static readonly object configurationSync=new();
    // Read, change and save service.json as one step: the service thread and the control thread both save it.
    internal static void UpdateConfiguration(Action<ServiceConfiguration> change)
    {
        lock(configurationSync){var config=Configuration();change(config);SaveConfiguration(config);}
    }
    internal static void SaveConfiguration(ServiceConfiguration config)
    {
        PhysicalHideLease.WriteAtomic(ConfigurationPath,JsonSerializer.Serialize(config));
    }
    internal static ServiceConfiguration Configuration()
    {
        lock(configurationSync)return JsonSerializer.Deserialize<ServiceConfiguration>(File.ReadAllText(ConfigurationPath))??throw new JsonException("Service configuration is empty.");
    }
    // A damaged file (power loss mid-write) must not stop the service or block a repair install;
    // only calibration and preferences are lost.
    internal static ServiceConfiguration ConfigurationOrDefaults()
    {
        lock(configurationSync) {
            try {return Configuration();}
            catch(FileNotFoundException) { }
            // Someone deleted the folder: create it again with the rights setup gives it.
            catch(DirectoryNotFoundException) {Directory.CreateDirectory(DirectoryPath);ServiceSetup.SecureDirectory(DirectoryPath,new SecurityIdentifier("S-1-5-32-545"));}
            catch(JsonException ex) {
                File.Move(ConfigurationPath,ConfigurationPath+".damaged",true);
                Log("Damaged service.json moved to service.json.damaged; defaults restored: "+ex.Message);
            }
            var defaults=new ServiceConfiguration{OwnerSid="S-1-5-32-545",InputOnly=false}; // as ServiceSetup.ConfigureMachine
            SaveConfiguration(defaults);return defaults;
        }
    }
    internal static void Log(string message)
    {
        lock(sync) {
            string line=$"{DateTimeOffset.Now:O} {message}";lines.Enqueue(line);while(lines.Count>40)lines.Dequeue();
            try {
                string path=Path.Combine(DirectoryPath,"service.log");
                if(File.Exists(path) && new FileInfo(path).Length>2_000_000)File.Move(path,path+".previous",true);
                File.AppendAllText(path,line+Environment.NewLine);
            } catch(IOException) { } catch(UnauthorizedAccessException) { }
        }
    }
    internal static void Publish(ServiceSnapshot state)
    {
        long now=Environment.TickCount64;
        if(state.Phase==lastPhase && now-lastWrite<500)return;
        lastWrite=now;lastPhase=state.Phase;
        state.Updated=DateTimeOffset.Now;
        lock(sync)state.Log=lines.TakeLast(8).ToArray();
        try {File.WriteAllText(StatusPath+".new",JsonSerializer.Serialize(state));File.Move(StatusPath+".new",StatusPath,true);}
        catch(IOException) { /* Readers can use the last complete status until the next update. */ }
        catch(UnauthorizedAccessException) { /* A reader can briefly prevent replacing the status file. */ }
    }
}

internal sealed class ControllerService : ServiceBase
{
    private readonly CancellationTokenSource shutdown=new();
    private Task? worker;
    internal ControllerService() {ServiceName=ServiceFiles.Name;CanStop=true;CanShutdown=true;AutoLog=false;}
    protected override void OnStart(string[] args)
    {
        if(!WindowsIdentity.GetCurrent().IsSystem)throw new InvalidOperationException("The controller service requires the LocalSystem account.");
        // A worker that ends without a stop request (startup error) must not leave the
        // service "Running" while idle; exiting lets the service recovery restart it.
        worker=Task.Run(()=>Run(shutdown.Token)).ContinueWith(_=>{if(!shutdown.IsCancellationRequested)Environment.Exit(1);},TaskScheduler.Default);
    }
    protected override void OnStop()
    {
        shutdown.Cancel();RequestAdditionalTime(15_000);
        if(worker is not null && !worker.Wait(12_000)) {
            ServiceFiles.Log("Shutdown exceeded the timeout.");
            // The worker is stuck and this process ends now, so give the physical controller back here.
            try {PhysicalHideLease.Recover();}
            catch(Exception ex) {ServiceFiles.Log("Releasing the hiding rule failed: "+ex.Message);}
        }
    }
    // Windows sends its shutdown without a pending state, in which RequestAdditionalTime throws; services get about 5 s.
    protected override void OnShutdown(){shutdown.Cancel();worker?.Wait(4_000);}
    // Pause hands the physical controller back to games without stopping the service;
    // set from the tray app (user-defined service controls) or the View + Menu hold.
    private static volatile bool paused;
    private static volatile int rumblePercent=100;
    private static volatile int gyroReconstructionMs=(int)new BridgeSettings().GyroReconstructionMilliseconds;
    // Controller setting requests, handled by the running session.
    private static readonly System.Collections.Concurrent.ConcurrentQueue<int> padCommands=new();
    // Gyro diagnostics stay armed across reconnects until switched off.
    private static volatile bool gyroDiagnostics;
    protected override void OnCustomCommand(int command)
    {
        if(command==ServiceCommands.Pause){paused=true;ServiceFiles.Log("Paused from the app.");}
        else if(command==ServiceCommands.Resume){paused=false;ServiceFiles.Log("Resumed from the app.");}
        else if(command is PadCommands.Refresh or ServiceCommands.GyroMeterOn or ServiceCommands.GyroMeterOff || ServiceCommands.IsCalibration(command) || PadCommands.Parse(command) is not null) {
            if(command==ServiceCommands.GyroMeterOn)gyroDiagnostics=true;
            else if(command==ServiceCommands.GyroMeterOff)gyroDiagnostics=false;
            if(padCommands.Count<8)padCommands.Enqueue(command);
        }
        else if(ServiceCommands.GyroReconstructionMs(command) is int reconstruction) {
            gyroReconstructionMs=reconstruction;
            try {ServiceFiles.UpdateConfiguration(config=>config.GyroReconstructionMs=reconstruction);}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) {ServiceFiles.Log("Gyro smoothing not saved: "+ex.Message);}
        }
        else if(ServiceCommands.RumblePercent(command) is int percent) {
            rumblePercent=percent;
            try {ServiceFiles.UpdateConfiguration(config=>config.RumblePercent=percent);}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) {ServiceFiles.Log("Vibration strength not saved: "+ex.Message);}
        }
    }

    // The preset with this user's gyro calibration from service.json; an invalid one falls back to the preset.
    private static BridgeSettings CalibratedSettings()
    {
        var settings=new BridgeSettings();
        try {
            var config=ServiceFiles.Configuration();
            if(config.GyroBias is {Length:3} bias)settings.GyroBias=bias;
            if(config.GyroCountsPerDps is double scale)settings.GyroCountsPerDps=scale;
            if(config.GyroAlignXDegrees is double tilt)settings.GyroAlignXDegrees=tilt;
            SettingsValidation.Validate(settings);
            return settings;
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException) {
            ServiceFiles.Log("Gyro calibration not used; using the preset: "+ex.Message);return new BridgeSettings();
        }
    }
    private static bool KeepCalibration(CalibrationChange change)
    {
        try {
            ServiceFiles.UpdateConfiguration(config=>{
                if(change.Reset){config.GyroBias=null;config.GyroCountsPerDps=null;config.GyroAlignXDegrees=null;}
                if(change.Bias is {} bias)config.GyroBias=bias;
                if(change.CountsPerDps is double scale)config.GyroCountsPerDps=scale;
                if(change.AlignXDegrees is double tilt)config.GyroAlignXDegrees=tilt;
            });
            return true;
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException) {ServiceFiles.Log("Gyro calibration not saved: "+ex.Message);return false;}
    }

    private static bool NexusRunning()
    {
        // Nexus 2 runs as HJC.GameSir.Nexus2_0; match later versions by name too.
        var all=Process.GetProcesses();
        bool found=all.Any(p=>p.ProcessName.StartsWith("HJC.GameSir",StringComparison.OrdinalIgnoreCase) ||
            (p.ProcessName.Contains("GameSir",StringComparison.OrdinalIgnoreCase) && p.ProcessName.Contains("Nexus",StringComparison.OrdinalIgnoreCase)));
        foreach(var p in all)p.Dispose();
        return found;
    }

    private static async Task Run(CancellationToken stop)
    {
        var state=new ServiceSnapshot{SystemAccount=WindowsIdentity.GetCurrent().IsSystem,SessionId=Process.GetCurrentProcess().SessionId,DeveloperMode=Program.DeveloperModeEnabled};
        ServiceFiles.Log($"Service started: SYSTEM={state.SystemAccount}; session={state.SessionId}; developerMode={state.DeveloperMode}.");
        // The owned hiding rule stays while the bridge is on, including while it waits,
        // so a controller that turns on is already hidden from other applications.
        PhysicalHideLease? hiding=null;
        var gate=new ConnectionGate();
        string lastError="",releaseError="";
        string? lastDevices=null; // null, so an empty list is logged once too
        // Attempts in a row without motion data; from the third on, the app says so instead of only waiting.
        int failed=0;
        // Since when Windows' input API has not reported a controller that Plug and Play shows.
        long? unreportedSince=null;
        // Nexus, a driver problem or several receivers pause the bridge, so the physical
        // controller is released then. A failed release is retried on the next pass.
        void ReleaseHiding()
        {
            if(hiding is null)return;
            try {hiding.Dispose();hiding=null;releaseError="";}
            catch(Exception ex) {if(ex.Message!=releaseError){releaseError=ex.Message;ServiceFiles.Log("Releasing the hiding rule failed; retrying: "+ex.Message);}}
        }
        void Ended(GateAction result)
        {
            if(result!=GateAction.Release)return;
            ServiceFiles.Log($"Connection failed {ConnectionGate.MaximumFailures} times with the controller present; the physical controller is released until it reconnects.");
            ReleaseHiding();
        }
        try {
            var config=ServiceFiles.ConfigurationOrDefaults();
            _=new SecurityIdentifier(config.OwnerSid);
            rumblePercent=Math.Clamp(config.RumblePercent,0,100);paused=false;
            gyroReconstructionMs=ServiceCommands.SnapReconstruction(config.GyroReconstructionMs??(int)new BridgeSettings().GyroReconstructionMilliseconds);
            var combo=new HoldCombo(PadButtons.View|PadButtons.Menu,2000);
            if(config.InputOnly)PhysicalHideLease.Recover();
            while(!stop.IsCancellationRequested) {
                state.Connected=state.TelemetryFresh=state.VirtualController=false;state.Battery=null;state.Charging=false;state.Attention=failed>=3?"failed":"";
                state.Paused=paused;state.RumblePercent=rumblePercent;state.GyroReconstructionMs=gyroReconstructionMs;state.GyroCalibration=new();state.Pad=new();state.FastButtons=0;
                while(padCommands.TryDequeue(out _)){ } // no session: nothing to apply them to
                try {
                    if(!config.InputOnly) {
                        try {
                            // A rule left by an interrupted session. In the loop, because the driver can come up later; first, because the checks
                            // below can fail for good while the controller is still hidden.
                            if(hiding is null)PhysicalHideLease.Recover();
                            PhysicalHideLease.CheckAvailable();
                            if(!HIDMaestro.HMContext.IsUsbipBackendAvailable)throw new IOException("The virtual USB driver is missing. Complete G7 InputBridge setup.");
                        } catch(Exception ex) {
                            if(ex.Message!=lastError){lastError=ex.Message;ServiceFiles.Log("Drivers: "+ex.Message);}
                            ReleaseHiding();state.Phase=ex.Message;state.Attention=ex is HidHideConflictException?"hidhide":"driver";ServiceFiles.Publish(state);await Task.Delay(2000,stop);continue;}
                    }
                    if(NexusRunning()) {
                        ReleaseHiding();state.Phase="Close GameSir Nexus to use the bridge";state.Attention="close-nexus";ServiceFiles.Publish(state);await Task.Delay(2000,stop);continue;
                    }
                    // Read-only Plug and Play check: the controller is not opened while it is off.
                    // An unreadable device list is skipped, not mistaken for an absent controller.
                    if(ReceiverScanner.Scan() is not { } scanned){await Task.Delay(500,stop);continue;}
                    var receivers=scanned.Where(r=>config.PreferredLocation.Length==0 || r.Location==config.PreferredLocation).ToArray();
                    // The dock and the cabled controller can both be plugged in: use the one the controller is on.
                    receivers=ReceiverPresence.Choose(receivers,r=>r.ControllerPresent,r=>ReceiverPresence.IsSessionRoot(r.InstanceId));
                    if(receivers.Length>1) {
                        ReleaseHiding();state.Attention="multiple-controllers";state.Phase="More than one GameSir found; no device selected automatically";
                        ServiceFiles.Publish(state);await Task.Delay(500,stop);continue;
                    }
                    bool present=receivers.Length==1 && receivers[0].ControllerPresent;
                    var action=gate.Next(present,Environment.TickCount64);
                    if(!present) {
                        lastError="";unreportedSince=null;
                        string seen=string.Join("; ",ReceiverScanner.Describe());
                        if(seen!=lastDevices){lastDevices=seen;ServiceFiles.Log("Waiting for the controller. GameSir USB devices: "+(seen.Length==0?"none":seen));}
                    }
                    state.Location=receivers.Length==1?receivers[0].Location:"";
                    if(!gate.HoldHiding || paused)ReleaseHiding();
                    // Dock <-> cable switch: a lease taken for the other root would fail the new session.
                    else if(hiding is not null && receivers.Length==1 && ReceiverPresence.IsSessionRoot(receivers[0].InstanceId) &&
                        !string.Equals(hiding.Root,receivers[0].InstanceId,StringComparison.OrdinalIgnoreCase))ReleaseHiding();
                    if(gate.HoldHiding && !paused && receivers.Length==1 && !config.InputOnly && hiding is null) {
                        hiding=PhysicalHideLease.BeforeConnection(receivers[0].Location,receivers[0].InstanceId);
                        // The controller was on before the bridge, so Steam can already have it open.
                        if(hiding is not null && gate.ReconnectAfterHiding(hiding.NewlyHidden,present && ReceiverPresence.IsSessionRoot(receivers[0].InstanceId))) {
                            PhysicalHideLease.Reconnect(hiding.Root);
                            state.Phase="Reconnecting the controller";ServiceFiles.Publish(state);await Task.Delay(2000,stop);continue;
                        }
                    }
                    if(action!=GateAction.Start) {
                        bool otherMode=!present && ReceiverScanner.OtherModePresent();
                        state.Attention=gate.Released?"connection":otherMode?"controller-mode":"";
                        state.Phase=gate.Released?"Connection failed three times; the physical controller works normally until it reconnects":
                            otherMode?"The GameSir G7 Pro is in a mode without the GIP channel":"Waiting for the GameSir G7 Pro";
                        ServiceFiles.Publish(state);await Task.Delay(500,stop);continue;
                    }
                    bool hidingApplies=ReceiverPresence.IsSessionRoot(receivers[0].InstanceId);
                    // GameInput may still be starting right after sign-in, so an enumeration
                    // error gets the same grace period as a controller it does not report yet.
                    ControllerDevice[] devices;
                    try {devices=(await GameInputTransport.EnumerateAsync(receivers[0].Location,receivers[0].InstanceId,stop)??[]).Where(d=>G7DeviceCatalog.IsSupported(G7DeviceCatalog.Vendor,d.ProductId) && d.PhysicalKey==receivers[0].Location).ToArray();}
                    catch(Exception ex) when(!stop.IsCancellationRequested) {
                        devices=[];
                        if(ex.Message!=lastError){lastError=ex.Message;ServiceFiles.Log("Connection: "+ex.Message);}
                    }
                    if(devices.Length!=1) {
                        unreportedSince??=Environment.TickCount64;
                        if(Environment.TickCount64-unreportedSince>=ConnectionGate.ReportGraceMilliseconds)state.Attention="failed";
                        Ended(gate.NotReported(Environment.TickCount64,hidingApplies));
                        state.Phase="Waiting for Windows to report the GameSir G7 Pro";
                        ServiceFiles.Publish(state);await Task.Delay(500,stop);continue;
                    }
                    var device=devices[0];unreportedSince=null;
                    bool received=false;string? reconnect=null;
                    try {
                        await using var session=new BridgeSession();
                        session.Log+=ServiceFiles.Log;
                        session.Settings=CalibratedSettings();
                        try {
                            session.Start(device);bool requested=false;var started=Stopwatch.StartNew();
                            long nextOutputAttempt=0,nextNexusCheck=0;string outputError="";
                            while(session.IsRunning && !stop.IsCancellationRequested) {
                                if(started.ElapsedMilliseconds>=nextNexusCheck) {
                                    nextNexusCheck=started.ElapsedMilliseconds+2000;
                                    // Nexus started mid-session would talk to the receiver at the same time.
                                    if(NexusRunning()) {ServiceFiles.Log("GameSir Nexus started; closing the bridge session.");break;}
                                }
                                var s=session.Status;
                                if(s.TelemetryPackets>0 && !received){received=true;failed=0;if(state.Attention=="failed")state.Attention="";}
                                session.RumblePercent=rumblePercent;session.GyroReconstructionMs=gyroReconstructionMs;state.GyroReconstructionMs=gyroReconstructionMs;
                                // A setting changed while the previous one is still being saved waits for it instead of being refused.
                                while(padCommands.TryPeek(out int next) && !(PadCommands.Parse(next) is not null && session.PadBusy) && padCommands.TryDequeue(out int padCommand))ServiceFiles.Log(session.PadCommand(padCommand));
                                if(session.TakeCalibration() is {} change && !KeepCalibration(change))session.CalibrationNotSaved();
                                state.GyroCalibration=session.Calibration;
                                if(gyroDiagnostics && !session.GyroArmed)ServiceFiles.Log(session.PadCommand(ServiceCommands.GyroMeterOn));
                                if(s.Input.HasTelemetry && combo.Observe(s.Input.Pad.Buttons,started.ElapsedMilliseconds)) {
                                    paused=!paused;ServiceFiles.Log(paused?"Paused with View + Menu.":"Resumed with View + Menu.");
                                }
                                state.Paused=paused;state.RumblePercent=rumblePercent;
                                if(s.Connected && !requested && device.ProductId==0x100A) {session.RequestGyro();requested=true;}
                                state.Phase=s.Phase;state.Connected=s.Connected;state.TelemetryFresh=s.Input.HasTelemetry;
                                state.TelemetryPackets=s.TelemetryPackets;state.VirtualController=s.SteamActive;
                                state.OutputReports=session.OutputReports;state.OutputReport=session.LastOutputReport;
                                state.Battery=s.Telemetry?.Battery;state.Charging=s.Telemetry?.Charging??false;state.FullResolutionAxes=s.Input.HasGamepad;
                                state.Pad=s.Pad;state.FastButtons=session.FastButtons;state.FeedbackPackets=s.Haptics;state.RumbleUpdates=session.RumbleUpdates;
                                state.SourceReport=s.Telemetry is null?"":Convert.ToHexString(s.Telemetry.Report);
                                state.Buttons=s.Input.Pad.Buttons.ToString();
                                var p=s.Input.Pad;state.Axes=$"L {p.LX},{p.LY} R {p.RX},{p.RY} T {p.LT},{p.RT}";
                                var m=s.Telemetry;state.Motion=m is null?"":$"G {m.GX},{m.GY},{m.GZ} A {m.AX},{m.AY},{m.AZ}";
                                if(s.SteamActive && hiding is null) {
                                    // A creation that finished just after its time limit, when the hiding rule was already
                                    // released: close it, or games would see both controllers.
                                    ServiceFiles.Log("Virtual controller finished too late; closing it and starting over.");
                                    session.StopSteam();state.VirtualController=false;
                                } else if(paused) {
                                    // Pass-through: no virtual controller and no hiding, so games see the physical pad.
                                    if(s.SteamActive)session.StopSteam();
                                    if(hiding is not null){ReleaseHiding();state.HiddenInstance="";}
                                    state.Attention="";state.Phase="Paused, the physical controller is available to games";
                                    nextOutputAttempt=0;
                                } else if(s.Input.HasTelemetry) {
                                    if(config.InputOnly)state.Phase="Background input active (service probe)";
                                    else if(s.SteamActive)state.Phase="Active, GameSir to Steam Controller";
                                    else if(started.ElapsedMilliseconds>=nextOutputAttempt) {
                                        nextOutputAttempt=started.ElapsedMilliseconds+15000;
                                        state.Phase="Connecting virtual Steam Controller";ServiceFiles.Publish(state);
                                        try {
                                            // A rule for another edition's root, or one that misses an input instance, is replaced.
                                            if(hiding is not null && !(string.Equals(hiding.Root,session.NativeInstanceId,StringComparison.OrdinalIgnoreCase) && hiding.CoversCurrentInputs()))ReleaseHiding();
                                            if(hiding is null) {
                                                hiding=new PhysicalHideLease(session.NativeInstanceId,device.PhysicalKey);
                                                // First pairing: close and reopen once with the complete hide list
                                                // already active; the reconnect below ends handles other applications have.
                                                if(gate.ReconnectAfterHiding(hiding.NewlyHidden,true))reconnect=hiding.Root;
                                                state.Phase="First pairing; closing previous physical input connection";
                                                ServiceFiles.Log(state.Phase);ServiceFiles.Publish(state);break;
                                            }
                                            if(!string.Equals(hiding.Root,session.NativeInstanceId,StringComparison.OrdinalIgnoreCase))throw new IOException("The paired controller instance changed.");
                                            state.HiddenInstance=session.NativeInstanceId;
                                            // Bounded: a hung HIDMaestro creation must not freeze the service loop.
                                            bool startedOutput=await Task.Run(()=>session.StartSteam(physicalInputHidden:true),stop).WaitAsync(TimeSpan.FromSeconds(20),stop);
                                            if(!startedOutput)nextOutputAttempt=started.ElapsedMilliseconds+1000; // motion gap, not a failure
                                            else {outputError="";state.Attention="";gate.OutputStarted();}
                                        } catch(Exception ex) when(!stop.IsCancellationRequested) {
                                            outputError="Virtual output: "+ex.Message;state.Attention=ex is HidHideConflictException?"hidhide":"output";ServiceFiles.Log(outputError);
                                            hiding?.Dispose();hiding=null;state.HiddenInstance="";
                                            // A persistent output error must not hide/unhide the controller forever.
                                            if(gate.OutputFailed()==GateAction.Release) {
                                                ServiceFiles.Log($"Virtual output failed {ConnectionGate.MaximumFailures} times; the physical controller is released until it reconnects.");
                                                break;
                                            }
                                        }
                                    } else if(outputError.Length!=0)state.Phase=outputError;
                                }
                                ServiceFiles.Publish(state);
                                if(started.Elapsed>TimeSpan.FromSeconds(45) && s.TelemetryPackets==0)throw new IOException("No GameSir telemetry within 45 seconds.");
                                await Task.Delay(100,stop);
                            }
                        } finally {
                            await session.StopAsync();state.HiddenInstance="";
                            // A calibration that finished just before the session ended is still kept.
                            if(session.TakeCalibration() is {} change)KeepCalibration(change);
                        }
                    } finally {
                        if(!stop.IsCancellationRequested)Ended(gate.SessionEnded(received,hidingApplies));
                    }
                    if(reconnect is not null && !stop.IsCancellationRequested)PhysicalHideLease.Reconnect(reconnect);
                    if(received)lastError="";else failed++;
                    await Task.Delay(2000,stop);
                } catch(OperationCanceledException) when(stop.IsCancellationRequested) {break;}
                catch(Exception ex) {
                    state.Phase=ex.Message;failed++;
                    if(ex is HidHideConflictException)state.Attention="hidhide";
                    // A repeated identical failure is logged once, not on every attempt.
                    if(ex.Message!=lastError){lastError=ex.Message;ServiceFiles.Log("Connection: "+ex.Message);}
                    ServiceFiles.Publish(state);await Task.Delay(2000,stop);
                }
            }
        } catch(OperationCanceledException) when(stop.IsCancellationRequested) { }
        catch(Exception ex) {ServiceFiles.Log("Service error: "+ex);}
        finally {
            ReleaseHiding();
            state.Phase="Stopped";state.Connected=state.TelemetryFresh=state.VirtualController=false;
            state.Attention="";
            ServiceFiles.Log("Service stopped; owned controller session closed.");ServiceFiles.Publish(state);
        }
    }
}
