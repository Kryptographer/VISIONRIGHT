// Integration check for the shipping EXE. Compile this file alone with the Framework64
// C# compiler (/r:System.Windows.Forms.dll); run it in a fresh Windows Sandbox with the EXE path.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

internal static class DeckEntryTest
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static string folder;

    private static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static object Call(Form form, string name, params object[] args) { return form.GetType().GetMethod(name, Members).Invoke(form, args); }
    private static object Field(Form form, string name) { return form.GetType().GetField(name, Members).GetValue(form); }
    private static bool Preparing(Form form) { return (bool)Field(form, "provisioning"); }
    private static void FinishSetup(Form form)
    {
        var clock = Stopwatch.StartNew();
        while (Preparing(form) && clock.ElapsedMilliseconds < 12000) { Application.DoEvents(); Thread.Sleep(10); }
        Require(!Preparing(form), "Display setup did not finish.");
        Require(!((BackgroundWorker)Field(form, "worker")).IsBusy, "Unexpected USB start.");
    }

    private static void Expect(Form form, string state)
    {
        Call(form, "WriteStatus", "Stopped");
        Require(Array.IndexOf(File.ReadAllLines(Path.Combine(folder, "status.txt")), "DeckMonitor=" + state) >= 0,
            "Expected DeckMonitor=" + state);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            Require(Environment.UserName.Equals("WDAGUtilityAccount", StringComparison.OrdinalIgnoreCase),
                "Only run this test in a fresh Windows Sandbox.");
            folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Visionright");
            Require(!Directory.Exists(folder), "A fresh guest profile is required.");
            var app = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            app.GetType("Visionright.EmbeddedSdk", true).GetMethod("Register", Members).Invoke(null, null);
            var outputs = (System.Collections.IList)app.GetType("Visionright.VirtualScreen", true).GetMethod("Outputs", Members).Invoke(null, null);
            Require(outputs.Count == 0, "This test needs a guest without a virtual display driver.");
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder, "settings.ini"), new[] { "Mode=8", "Outline=0" });
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var type = app.GetType("Visionright.MainForm", true);
            using (var form = (Form)Activator.CreateInstance(type, Members, null, new object[] { false, false, false }, null))
            {
                Expect(form, "NotRequested");
                Require(!form.Visible && !Preparing(form), "Tray startup must not change the display layout.");
                Call(form, "ShowStudio");
                Require(Preparing(form), "Opening the studio with saved Deck must request the monitor.");
                Expect(form, "Opening");
                ((IButtonControl)Field(form, "deckMonitorButton")).PerformClick();
                FinishSetup(form);
                Expect(form, "BoardOnly");
                form.Hide(); Call(form, "ShowStudio");
                Require(!Preparing(form), "Reopening the studio must respect a deliberate close.");

                var nav = Field(form, "nav");
                var selected = nav.GetType().GetProperty("SelectedIndex", Members);
                selected.SetValue(nav, 3, null); // Fit
                selected.SetValue(nav, 7, null); // Deck
                Require(Preparing(form), "Entering Deck must request the monitor without another click.");
                FinishSetup(form);
                Expect(form, "Unavailable");
                Require(((Control)Field(form, "modeNote")).Text.Contains("Board only") &&
                    ((Control)Field(form, "start")).Text == "Stream board only", "Missing driver must not look interactive.");
                form.Hide(); Call(form, "ShowStudio");
                Require(!Preparing(form), "A failed attempt must not loop when the studio is shown again.");
                ((IButtonControl)Field(form, "deckMonitorButton")).PerformClick();
                Require(Preparing(form), "An explicit retry should recheck the driver.");
                FinishSetup(form);
            }
            using (var form = (Form)Activator.CreateInstance(type, Members, null, new object[] { false, false, false }, null))
            {
                var handle = form.Handle; // RunInTray creates this hidden handle before an explicit --start.
                form.GetType().GetMethod("StartStreaming", Members).Invoke(form, null);
                Expect(form, "Opening");
                Require((bool)Field(form, "startWhenReady"), "Start must wait for Deck setup.");
                Call(form, "StopClicked"); // Do not open USB in this test.
                FinishSetup(form);
                Require(!(bool)Field(form, "startWhenReady"), "Stop during setup must cancel pending USB work.");
            }
            using (var form = (Form)Activator.CreateInstance(type, Members, null, new object[] { false, false, false }, null))
            {
                var handle = form.Handle;
                Call(form, "StartStreaming");
                FinishSetup(form);
                Expect(form, "Unavailable");
                Require(!((Stopwatch)Field(form, "rateClock")).IsRunning && (int)type.GetProperty("ExitCode", Members).GetValue(form, null) == 0,
                    "A failed interactive start must not silently open USB in board-only mode.");
            }
            Console.WriteLine("Passed: quiet restore, opening saved Deck, selecting Deck, explicit Start, cancel/close, missing driver, and retry.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error.GetBaseException().Message); return 1; }
    }
}
