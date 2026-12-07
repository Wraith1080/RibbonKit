using System.Diagnostics;
using System.Text.Json;

namespace RibbonKit.WinForms.Showcase;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        long start = Stopwatch.GetTimestamp();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        if (args.Length == 1 && args[0] == "--mdi")
        {
            using var workspace = new MdiShowcaseForm();
            Application.Run(workspace);
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-mdi")
        {
            Environment.ExitCode = MdiShowcaseChecks.Verify(args[1]);
            return;
        }
        if (args.Length == 2 && args[0] is "--verify-tab-shadow" or "--verify-tab-shadow-solid")
        {
            try
            {
                IndependentConsumer.TabMotionHandoffCheck.Verify(args[1], () => new MainForm(settingsDirectory: null),
                    solidOnly: args[0].EndsWith("-solid", StringComparison.Ordinal), shadow: true, editorTabId: "tab.inputs");
            }
            catch (Exception) { Environment.ExitCode = 1; } // The probe writes its exception to result.log.
            return;
        }
        if (args.Length == 2 && args[0] == "--check-theme-selector-hidden")
        {
            try { MainForm.CheckThemeSelectorHidden(args[1]); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "result.log"), "FAIL: " + error); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--check-backdrop-preferences-hidden")
        {
            try { MainForm.CheckBackdropPreferencesHidden(args[1]); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "result.log"), "FAIL: " + error); Environment.ExitCode = 1; }
            return;
        }
        bool persistenceProbe = args.Length == 4 && args[0] == "--persistence-probe";
        bool hoverProbe = args.Length == 3 && args[0] == "--check-backdrop-hover";
        bool editorProbe = args.Length == 3 && args[0] == "--check-backdrop-editors";
        bool startupProbe = hoverProbe || editorProbe || args.Length == 3 && args[0] == "--check-backdrop-startup";
        bool startupTrace = args.Length == 3 && args[0] == "--trace-startup";
        using var form = new MainForm(startupTrace ? MainForm.PrepareStartupTrace(args[1], args[2])
            : startupProbe ? MainForm.PrepareBackdropStartupSettings(args[1], Enum.Parse<RibbonWindowBackdrop>(args[2]))
            : persistenceProbe ? Path.GetFullPath(args[1]) : args.Length == 0 ? MainForm.DefaultSettingsDirectory : null);
        if (args.Length == 2 && args[0] is "--verify-control-samples" or "--verify-control-samples-desktop")
        {
            Environment.ExitCode = IndependentConsumer.ControlSamplesChecks.Verify(form, args[1], desktop: args[0] == "--verify-control-samples-desktop");
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2010-composed")
        {
            Environment.ExitCode = IndependentConsumer.Office2010CompositionChecks.Verify(form, form.Ribbon!, args[1], "Showcase");
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2010-options")
        {
            try { IndependentConsumer.Office2010OptionsChecks.VerifySample(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2010-application-menu")
        {
            try { IndependentConsumer.Office2010ApplicationMenuChecks.VerifySample(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2010-navigation")
        {
            try { IndependentConsumer.Office2010NavigationChecks.VerifySample(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2010-review")
        {
            try { IndependentConsumer.Office2010ReviewChecks.Verify(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2010-backstage")
        {
            try { IndependentConsumer.Office2010BackstageChecks.Verify(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2010-shell")
        {
            try { IndependentConsumer.Office2010ShellChecks.VerifySample(form, form.Ribbon!, args[1], "Showcase"); MainForm.CheckOffice2010Preferences(args[1]); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] is "--verify-office2007-shell" or "--verify-office2007-aero")
        {
            bool aero = args[0] == "--verify-office2007-aero";
            try
            {
                IndependentConsumer.Office2007ShellChecks.VerifySample(form, form.Ribbon!, args[1], "Showcase", aero);
                MainForm.CheckOffice2007Preferences(args[1], aero);
            }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2007-menu")
        {
            try { IndependentConsumer.Office2007ApplicationMenuChecks.VerifySample(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2007-backstage")
        {
            try { IndependentConsumer.Office2007BackstageChecks.VerifySample(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2007-companions")
        {
            try { IndependentConsumer.Office2007CompanionChecks.VerifySample(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "failure.log"), error.ToString()); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--verify-office2013-composed")
        {
            try { IndependentConsumer.Office2013CompositionChecks.Verify(form, form.Ribbon!, args[1], "Showcase"); }
            catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "result.log"), "FAIL: " + error); Environment.ExitCode = 1; }
            return;
        }
        if (args.Length == 2 && args[0] == "--measure-backstage")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.MeasureBackstagePerformance(args[1]); } finally { form.Close(); } };
        if (startupProbe)
        {
            form.Shown += async (_, _) =>
            {
                try
                {
                    await form.CheckBackdropStartup(args[1]);
                    if (hoverProbe) await form.CheckBackdropHover(args[1]);
                    if (editorProbe) await form.CheckEditorHover(args[1]);
                }
                catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "result.log"), "FAIL: " + error); Environment.ExitCode = 1; }
                finally { form.Close(); }
            };
        }
        using var startupBackground = startupProbe || startupTrace ? new StartupBackground() : null;
        startupBackground?.Show();
        if (startupTrace) startupBackground?.Activate();
        if (startupTrace) form.InstallStartupTrace(args[1], args[2]);
        if (args.Length == 2 && args[0] == "--watch-native-paint")
        {
            form.PrepareNativePaintWatch();
            form.Shown += async (_, _) =>
            {
                try { await form.WatchNativePaint(args[1]); }
                catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "result.log"), "FAIL: " + error); Environment.ExitCode = 1; }
                finally { form.Close(); }
            };
        }
        if (args.Length == 2 && args[0] == "--check-modal-layout-hidden")
        {
            try { form.CheckHiddenModalLayout(args[1]); }
            catch (Exception error)
            {
                Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "result.log"), "FAIL: " + error); Environment.ExitCode = 1;
            }
            return;
        }
        if (args.Length == 2 && args[0] == "--check-backdrop-off")
            form.Shown += async (_, _) =>
            {
                try { await form.CheckBackdropOff(args[1]); }
                catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "result.log"), "FAIL: " + error); Environment.ExitCode = 1; }
                finally { form.Close(); }
            };
        if (args.Length == 2 && args[0] == "--check-transparent-backstage")
            form.Shown += async (_, _) =>
            {
                try { await form.CheckTransparentBackstage(args[1]); }
                catch (Exception error) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "result.log"), "FAIL: " + error); Environment.ExitCode = 1; }
                finally { form.Close(); }
            };
        if (persistenceProbe)
            form.Shown += async (_, _) =>
            {
                await Task.Yield();
                try { await form.RunPersistenceProbe(args[2], args[3]); }
                catch (Exception error) { File.WriteAllText(args[3], error.ToString()); Environment.ExitCode = 1; }
                finally { form.Close(); }
            };
        if (args.Length == 2 && args[0] == "--capture-document-hover")
            form.Shown += async (_, _) => { await Task.Yield(); try { form.Backdrop = RibbonWindowBackdrop.Acrylic; await form.CaptureMotionInput(args[1], hoverOnly: true); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-document-hover-solid")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureMotionInput(args[1], hoverOnly: true); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-backstage-opaque")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureMotionInput(args[1], opaqueSlideOnly: true); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-backstage-opening")
            form.Shown += async (_, _) =>
            {
                await Task.Yield();
                try
                {
                    await form.CaptureBackstageOpening(args[1]);
                }
                finally { form.Close(); }
            };
        if (args.Length == 2 && args[0] == "--capture-motion-backdrop-tail")
            form.Shown += async (_, _) => { await Task.Yield(); try { form.Backdrop = RibbonWindowBackdrop.Acrylic; await form.CaptureMotionInput(args[1], tailOnly: true); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-motion-backdrop-interactions")
            form.Shown += async (_, _) => { await Task.Yield(); try { form.Backdrop = RibbonWindowBackdrop.Acrylic; await form.CaptureMotionInput(args[1], interactionsOnly: true); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-backdrop-density")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureBackdropDensity(args[1]); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-backdrop-menu")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureBackdropMenu(args[1]); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-backdrops")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureBackdrops(args[1]); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-backdrop-caption")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureBackdropCaption(args[1]); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-motion-interactions")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureMotionInput(args[1], interactionsOnly: true); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-motion-input-tail")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureMotionInput(args[1], tailOnly: true); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-motion-input")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureMotionInput(args[1]); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-backstage-motion")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.CaptureBackstageMotion(args[1]); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--verify-backstage-playback")
            form.Shown += async (_, _) => { await Task.Yield(); try { await form.VerifyBackstagePlayback(args[1]); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-view")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureView(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-review")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureReview(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-review-followup")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureReviewFollowup(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-tab-scrollers")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureReviewFollowup(args[1], true); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-simplified")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureSimplified(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-command-icons")
            form.Shown += (_, _) => form.BeginInvoke(() => { form.CaptureCommandIcons(args[1]); form.Close(); });
        if (args.Length == 2 && args[0] is "--capture-options" or "--capture-options-touch")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureOptions(args[1], args[0] == "--capture-options-touch"); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-customization")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureCustomization(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-messages")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureMessages(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-command-menus")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureCommandMenus(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-density")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureDensity(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-modal")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureModal(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-galleries")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureGalleries(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture-galleries-backdrop")
            form.Shown += async (_, _) => { await Task.Yield(); try { form.Backdrop = RibbonWindowBackdrop.Acrylic; await form.CaptureGalleries(args[1]); } finally { form.Close(); } };
        if (args.Length == 2 && args[0] == "--capture-backstage")
            form.Shown += async (_, _) => { await Task.Yield(); await form.CaptureBackstage(args[1]); form.Close(); };
        if (args.Length == 2 && args[0] == "--capture")
            form.Shown += (_, _) => form.BeginInvoke(() => { form.CaptureSnapshots(args[1]); form.Close(); });
        if (args.Length == 1 && args[0] == "--measure-startup")
            form.Shown += (_, _) => form.BeginInvoke(() =>
            {
                form.PaintRibbonForMeasurement();
                form.Update();
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    ManagedReadyMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds,
                    ProcessAgeMs = (DateTime.UtcNow - Process.GetCurrentProcess().StartTime.ToUniversalTime()).TotalMilliseconds
                }));
                form.Close();
            });
        Application.Run(form);
    }
    // Owned diagnostic background distinguishes unrevealed/cloaked frames from
    // actual first content frames without capturing unrelated desktop content.
    private sealed class StartupBackground : Form
    {
        internal StartupBackground()
        {
            StartPosition = FormStartPosition.Manual; Bounds = Screen.PrimaryScreen!.Bounds;
            BackColor = Color.Fuchsia; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;
        }
        protected override bool ShowWithoutActivation => true;
    }
}
