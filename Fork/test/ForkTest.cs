// AI declaration: Copilot. Claude (Anthropic) writes, FrUct1s plans, reviews and tests. See Fork/README.md.
//
// Starts the built plugin without ACT, with an empty configuration, and uses everything this fork changes.
// Writes pictures of the windows to Fork/out/test. Compiled by Windows PowerShell, so only C# 5.
using System;
using System.Collections;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

public static class ForkTest
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    const string English = "English (default)";
    const string Phase = @"\bP(\d+)\b";

    static Assembly plugin;
    static string output;
    static int failed;

    static void Check(string what, bool ok)
    {
        Console.WriteLine((ok ? "OK    " : "FAIL  ") + what);
        if (!ok) failed++;
    }

    // ---- access to the plugin's internals ----

    static Type PluginType(string name)
    {
        return plugin.GetType("Triggernometry." + name, true);
    }

    static MemberInfo Member(object o, string name)
    {
        for (Type t = o.GetType(); t != null; t = t.BaseType)
        {
            MemberInfo member = (MemberInfo)t.GetProperty(name, All | BindingFlags.DeclaredOnly) ?? t.GetField(name, All | BindingFlags.DeclaredOnly);
            if (member != null) return member;
        }
        throw new MissingMemberException(o.GetType().Name, name);
    }

    static T Get<T>(object o, string name)
    {
        MemberInfo member = Member(o, name);
        PropertyInfo property = member as PropertyInfo;
        return (T)(property != null ? property.GetValue(o, null) : ((FieldInfo)member).GetValue(o));
    }

    static void Set(object o, string name, object value)
    {
        MemberInfo member = Member(o, name);
        PropertyInfo property = member as PropertyInfo;
        if (property != null) property.SetValue(o, value, null);
        else ((FieldInfo)member).SetValue(o, value);
    }

    static object Call(object o, string name, params object[] args)
    {
        return o.GetType().GetMethods(All).First(m => m.Name == name && m.GetParameters().Length == args.Length).Invoke(o, args);
    }

    // ---- windows ----

    static void Wait(int milliseconds)
    {
        DateTime end = DateTime.Now.AddMilliseconds(milliseconds);
        while (DateTime.Now < end)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    static void Picture(Control control, string name)
    {
        Wait(300);
        using (Bitmap bitmap = new Bitmap(control.Width, control.Height))
        {
            control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, control.Size));
            bitmap.Save(Path.Combine(output, name + ".png"));
        }
    }

    static void ScreenPicture(string name)
    {
        using (Bitmap bitmap = new Bitmap(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(0, 0, 0, 0, bitmap.Size);
            bitmap.Save(Path.Combine(output, name + ".png"));
        }
    }

    /// <summary> Runs the action in the next window that opens and waits for an answer. </summary>
    static void InNextDialog(Action<Form> action)
    {
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 600 };
        timer.Tick += (sender, e) =>
        {
            timer.Stop();
            action(Application.OpenForms.Cast<Form>().Last());
        };
        timer.Start();
    }

    // ---- plugin ----

    static object StartPlugin(Form window)
    {
        Type type = PluginType("Core.RealPlugin");
        type.GetMethod("ResetPlugin").Invoke(null, null);
        object instance = type.GetProperty("Instance").GetValue(null, null);
        Set(instance, "ConfigPath", output);
        Set(instance, "pluginPath", output);
        Set(instance, "pluginName", "Triggernometry.dll");
        Set(instance, "mainform", window);
        TabPage page = new TabPage();
        window.Controls.OfType<TabControl>().First().TabPages.Add(page);
        Call(instance, "InitPlugin", page, new Label());
        Wait(1000);
        return instance;
    }

    static object Scope(int scope)
    {
        return Enum.ToObject(PluginType("Core.Configuration+Substitution+SubstitutionScopeEnum"), scope);
    }

    static object Substitution(string search, string replace, bool regex, bool enabled, int scope = 8)
    {
        object sub = Activator.CreateInstance(PluginType("Core.Configuration+Substitution"));
        Set(sub, "SearchFor", search);
        Set(sub, "ReplaceWith", replace);
        Set(sub, "Scope", Scope(scope));
        Set(sub, "IsRegex", regex);
        Set(sub, "Enabled", enabled);
        return sub;
    }

    static int Count(object config, string property, bool value)
    {
        return Get<IList>(config, "Substitutions").Cast<object>().Count(sub => Get<bool>(sub, property) == value);
    }

    static void TestReplace(object config)
    {
        IList subs = Get<IList>(config, "Substitutions");
        subs.Add(Substitution("White Mage", "healer", false, true, 9));
        subs.Add(Substitution(Phase, "phase $1", true, true));
        subs.Add(Substitution("Scholar", "healer", false, false));
        subs.Add(Substitution(@"\s*\(.*?\)", "", true, true));
        subs.Add(Substitution("AoE", "area attack", false, true));
        subs.Add(Substitution(@"Lv\.?\s?(\d+)", "level $1", true, false, 14));

        string text = (string)Call(config, "PerformSubstitution", "P2 AoE (big) Scholar White Mage Lv. 9", Scope(8));
        Check("replaced: " + text, text == "phase 2 area attack Scholar healer Lv. 9");
        Check("invalid regex keeps the text", (string)Call(Substitution("(", "x", true, true), "Replace", "a(b") == "a(b");
        string runaway = new string('a', 40) + "!";
        Check("endless regex keeps the text", (string)Call(Substitution("^(a+)+$", "x", true, true), "Replace", runaway) == runaway);
    }

    static void TestSettingsWindow(object instance, object config)
    {
        object ui = Get<object>(instance, "ui");
        using (Form form = (Form)Activator.CreateInstance(PluginType("UI.Forms.ConfigurationForm2"), true))
        {
            // As the settings button of the main window does it.
            Set(form, "plug", instance);
            TreeView tree = Get<TreeView>(form, "trvTrigger");
            tree.ImageList = Get<ImageList>(ui, "imlTriggerTree");
            tree.Nodes.Add((TreeNode)Get<TreeView>(ui, "treeView").Nodes[0].Clone());
            Call(form, "SettingsFromConfiguration", config);
            form.Show();
            Set(Get<object>(form, "btnSubstitutions"), "Checked", true);

            DataGridView list = Get<DataGridView>(form, "dgvSubstitutions");
            ToolStripItem save = Get<ToolStripItem>(form, "btnSubSave");
            Func<string, DataGridViewRow> row = search => list.Rows.Cast<DataGridViewRow>().Single(r => (string)r.Cells[2].Value == search);
            Action<int, string> click = (column, search) => Call(form, "subsList_CellClick", list, new DataGridViewCellEventArgs(column, row(search).Index));
            Action<int, int> clickHeader = (column, x) => Call(form, "subsList_ColumnHeaderMouseClick", list,
                new DataGridViewCellMouseEventArgs(column, -1, x, 5, new MouseEventArgs(MouseButtons.Left, 1, x, 5, 0)));

            Picture(form, "list");
            Check("all 6 entries are listed", list.RowCount == 6 && !save.Enabled);
            click(0, "Scholar");
            click(1, "AoE");
            Check("on/off and regex with a click", (bool)row("Scholar").Cells[0].Value && (bool)row("AoE").Cells[1].Value && save.Enabled);

            clickHeader(1, 5);
            clickHeader(2, 5);
            Picture(form, "filtered");
            Check("filter: regex only", list.RowCount == 4);
            clickHeader(1, list.Columns[1].Width - 5);
            Check("filter removed", list.RowCount == 6);

            save.PerformClick();
            Wait(300);
            string xml = File.ReadAllText(Path.Combine(output, "Triggernometry.config.xml"));
            Check("save button writes the file", !save.Enabled && xml.Contains("IsRegex=\"true\"") && xml.Contains("Enabled=\"false\""));

            click(0, "AoE");
            Check("changes wait for save or OK", Count(config, "Enabled", false) == 1);
            Call(form, "SettingsToConfiguration", config);
            Check("OK keeps on/off and regex", Count(config, "Enabled", false) == 2 && Count(config, "IsRegex", true) == 4);

            list.ClearSelection();
            row(Phase).Selected = true;
            InNextDialog(dialog =>
            {
                Picture(dialog, "edit");
                Check("regex is ticked in the edit window", Get<CheckBox>(dialog, "chkIsRegex").Checked);
                Get<TextBox>(dialog, "txtReplaceWith").Text = "PHASE $1";
                Get<Button>(dialog, "btnOk").PerformClick();
            });
            Get<ToolStripItem>(form, "btnSubEdit").PerformClick();
            Check("edited", (string)row(Phase).Cells[3].Value == "PHASE $1" && (bool)row(Phase).Cells[1].Value);

            InNextDialog(dialog =>
            {
                Get<TextBox>(dialog, "txtSearchFor").Text = "new";
                Get<Button>(dialog, "btnOk").PerformClick();
            });
            Get<ToolStripItem>(form, "btnSubAdd").PerformClick();
            Check("added once", list.RowCount == 7 && row("new") != null);
        }
    }

    static void TestUpdate(object instance, object config)
    {
        string url = Get<string>(config, "UpdateExternalChannelUrl");
        Check("updates come from " + url, url.StartsWith("https://github.com/FrUct1s/Triggernometry/"));
        object manifest;
        using (FileStream file = File.OpenRead(@"Fork\out\UpdateManifest.xml"))
        {
            manifest = new XmlSerializer(PluginType("Core.RealPlugin+UpdateManifest")).Deserialize(file);
        }
        Check("the update file has the version of the plugin", Get<Version>(manifest, "Version").Equals(plugin.GetName().Version));
        Check("asks before updating", (bool)Call(instance, "AskBeforeUpdate", manifest, url, new Version(1, 0, 0, 0)));
        Wait(2000);
        ScreenPicture("update");
    }

    public static int Run()
    {
        output = Path.GetFullPath(@"Fork\out\test");
        if (Directory.Exists(output)) Directory.Delete(output, true);
        Directory.CreateDirectory(output);
        File.Copy(@"Fork\out\zh-CN.triglations.xml", Path.Combine(output, "zh-CN.triglations.xml"));

        // An unexpected message box would wait forever.
        Thread watchdog = new Thread(() =>
        {
            Thread.Sleep(90000);
            Console.WriteLine("FAIL  no end after 90 seconds");
            ScreenPicture("stuck");
            Environment.Exit(1);
        }) { IsBackground = true };
        watchdog.Start();

        try
        {
            string bin = Path.GetFullPath(@"Source\Triggernometry\bin\Release");
            AppDomain.CurrentDomain.AssemblyResolve += (sender, e) =>
            {
                string file = Path.Combine(bin, new AssemblyName(e.Name).Name + ".dll");
                return File.Exists(file) ? Assembly.LoadFrom(file) : null;
            };
            plugin = Assembly.LoadFrom(Path.Combine(bin, "TriggernometryPlugin.dll"));
            Console.WriteLine("Version " + plugin.GetName().Version);

            Application.EnableVisualStyles();
            Form window = new Form { Width = 1000, Height = 700 };
            window.Controls.Add(new TabControl { Dock = DockStyle.Fill });
            window.Show();

            object instance = StartPlugin(window);
            object config = Get<object>(instance, "Config");
            Check("first start in Chinese, as in the official version", Get<string>(config, "Language").Contains("zh-CN"));
            Call(instance, "ChangeLanguage", new object[] { null });
            TestReplace(config);
            TestSettingsWindow(instance, config);
            Call(instance, "SaveCurrentConfig");
            Call(instance, "DeInitPlugin");

            instance = StartPlugin(window);
            config = Get<object>(instance, "Config");
            Check("English stays after a restart", Get<string>(config, "Language") == English);
            Check("substitutions stay after a restart", Count(config, "IsRegex", true) == 4 && Count(config, "Enabled", false) == 2);
            TestUpdate(instance, config);
        }
        catch (Exception e)
        {
            Console.WriteLine("FAIL  " + e);
            ScreenPicture("error");
            failed++;
        }
        Console.WriteLine(failed == 0 ? "All fine" : failed + " failed");
        return failed;
    }
}
