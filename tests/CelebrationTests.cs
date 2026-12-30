using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using ThreeCats;

internal static class CelebrationTests
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Birthday = "珣珣酱生日快乐喵";
    private static DateTime today;

    [STAThread]
    private static int Main()
    {
        string path = Path.GetFullPath("work/celebrations-" + Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            new Settings { CursorTheme = "off" }.Save(path);
            using (var pet = new PetForm(path))
            {
                var tray = Field<NotifyIcon>(pet, "tray");
                var festival = tray.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "节日换装");
                Check(festival.DropDownItems.OfType<ToolStripMenuItem>().Count() == 4, "tray exposes automatic mode and three holiday previews");
            }
            CheckMenuAim();
            CheckDates();
            CheckApplication(path);
            return 0;
        }
        catch (Exception exception)
        {
            Console.WriteLine("FAIL celebrations " + exception);
            return 1;
        }
        finally { File.Delete(path); }
    }

    private static void CheckDates()
    {
        Expect(new DateTime(2026, 10, 31), "Halloween", null);
        Expect(new DateTime(2026, 12, 25), "Christmas", null);
        Expect(new DateTime(2026, 12, 26), "None", null);
        Expect(new DateTime(2027, 1, 1), "None", null);
        Expect(new DateTime(2026, 2, 9), "None", null);
        Expect(new DateTime(2026, 2, 10), "SpringFestival", null);
        Expect(new DateTime(2026, 2, 17), "SpringFestival", null);
        Expect(new DateTime(2026, 2, 23), "SpringFestival", null);
        Expect(new DateTime(2026, 2, 24), "SpringFestival", null);
        Expect(new DateTime(2026, 3, 3), "SpringFestival", null);
        Expect(new DateTime(2026, 3, 4), "None", null);
        Expect(new DateTime(2026, 4, 6), "None", "伊伊酱生日快乐喵");
        Expect(new DateTime(2026, 1, 18), "None", Birthday);
        Expect(new DateTime(2031, 1, 18), "SpringFestival", Birthday);
        Expect(new DateTime(2025, 12, 21), "None", null);
        Expect(new DateTime(2026, 12, 21), "None", null);
        Expect(new DateTime(2026, 12, 22), "None", "主人们1周年快乐！");
        Expect(new DateTime(2027, 12, 22), "None", "主人们2周年快乐！");
        Expect(new DateTime(2028, 12, 21), "None", "主人们3周年快乐！");
        Expect(new DateTime(2100, 12, 22), "None", "主人们75周年快乐！");
    }

    private static void CheckApplication(string path)
    {
        today = new DateTime(2030, 12, 25);
        using (var pet = Open(path))
        {
            try
            {
                Check(Costume(pet) == "Christmas", "live date equips all cats");
                var erwan = (SpriteRenderer)typeof(CatWindow).GetField("renderer", Instance)
                    .GetValue(Field<CatWindow[]>(pet, "cats")[1]);
                var options = Field<ToolStripMenuItem>(pet, "festivalMenu").DropDownItems.OfType<ToolStripMenuItem>().ToArray();
                var scarf = options.Single(item => item.Text == "试穿春节围脖");
                var automatic = options.Single(item => item.Tag == null);
                scarf.PerformClick();
                Tick(pet);
                Check(erwan.WearScarf && Costume(pet) == "SpringFestival" && scarf.Checked, "holiday preview temporarily overrides the date");
                automatic.PerformClick();
                Check(!erwan.WearScarf && Costume(pet) == "Christmas" && automatic.Checked, "automatic mode restores the current holiday");
                options.Single(item => item.Text == "试穿万圣节装扮").PerformClick();
                Check(Costume(pet) == "Halloween" && !erwan.WearScarf, "Halloween preview does not use the knitted scarf");
                today = new DateTime(2031, 1, 1);
                Tick(pet);
                Check(Costume(pet) == "None", "live year rollover removes the old costume");
                Check(!erwan.WearScarf && automatic.Checked, "changing days clears the preview");
                today = new DateTime(2027, 2, 5);
                Tick(pet);
                Check(Costume(pet) == "SpringFestival" && erwan.WearScarf && automatic.Checked,
                    "New Year's Eve selects Erwan's knitted scarf");
                var costumes = Field<object>(pet, "costumeRenderer");
                var hats = (Bitmap[])costumes.GetType().GetField("hats", Instance).GetValue(costumes);
                var scarves = (Bitmap[])costumes.GetType().GetField("scarves", Instance).GetValue(costumes);
                int spring = (int)Property(Field<object>(pet, "celebration"), "Costume");
                Check(hats[spring] == null && scarves[spring] == null && hats.Any(hat => hat != null),
                    "Spring Festival keeps scarves without hats, while Christmas still has hats");
                today = new DateTime(2027, 2, 13);
                Tick(pet);
                Check(Costume(pet) == "SpringFestival" && erwan.WearScarf, "all three keep their scarves on day eight");
                today = new DateTime(2027, 2, 21);
                Tick(pet);
                Check(Costume(pet) == "None" && !erwan.WearScarf && automatic.Checked, "day sixteen restores the regular outfit");
                Check(!Greeting(pet).Visible && Seen(path).Length == 0, "ordinary days do not consume any automatic greeting");

                today = new DateTime(2031, 1, 18);
                Tick(pet);
                Check(Costume(pet) == "SpringFestival" && Greeting(pet).Visible && Greeting(pet).Text == Birthday,
                    "live birthday shows its greeting and keeps the festive outfit");
                Check(Seen(path).SequenceEqual(new[] { "2031-01-18" }), "automatic greeting is saved immediately");
                Greeting(pet).GetType().GetMethod("Present", Instance)
                    .Invoke(Greeting(pet), new object[] { double.MaxValue, Rectangle.Empty });
                Tick(pet);
                Check(!Greeting(pet).Visible, "a later tick cannot replay the same day's greeting");
                CheckCostumedDrag(pet);
            }
            finally { pet.Close(); }
        }

        using (var pet = Open(path))
        {
            try
            {
                Check(Costume(pet) == "SpringFestival" && !Greeting(pet).Visible,
                    "same-day restart restores the costume and suppresses the automatic greeting");
                today = new DateTime(2031, 4, 6);
                Tick(pet);
                Check(Greeting(pet).Visible && Greeting(pet).Text == "伊伊酱生日快乐喵" && Seen(path).Length == 2,
                    "a different birthday still plays after a same-day restart");
            }
            finally { pet.Close(); }
        }
    }

    private static void CheckCostumedDrag(PetForm pet)
    {
        var cats = Field<CatWindow[]>(pet, "cats");
        var layout = Field<CatLayout>(pet, "layout");
        CatWindow cat = cats[0];
        Size idle = SpriteRenderer.CatFrameSize(layout.Width);
        int padding = (cat.Width - idle.Width) / 2;
        Check(padding > 0 && cats.All(window => window.Size == idle + new Size(padding * 2, padding * 2)),
            "all costumes have room for their accessories");
        Point pointer = cat.PointToScreen(new Point(cat.Width / 2, cat.Height / 2));
        Point destination = new Point(pointer.X - 150, pointer.Y - 100);
        typeof(PetForm).GetMethod("BeginCatDrag", Instance).Invoke(pet, new object[] { cat, pointer, false });
        typeof(PetForm).GetMethod("UpdateDrag", Instance).Invoke(pet, new object[] { destination });
        Point grip = LiftRenderer.GripOffset(cat.CatId, layout.Width);
        grip.Offset(padding, padding);
        Check(cat.PointToScreen(grip) == destination && cat.Height > idle.Height + padding * 2,
            "the dressed cat keeps its scruff under the pointer when lifted");
        typeof(PetForm).GetMethod("CancelDrag", Instance).Invoke(pet, null);
        Check(cat.Size == idle + new Size(padding * 2, padding * 2),
            "cancelled drag returns to a dressed standing pose");
    }

    private static PetForm Open(string path)
    {
        var constructor = typeof(PetForm).GetConstructor(Instance, null,
            new[] { typeof(string), typeof(Random), typeof(Func<DateTime>) }, null);
        var pet = (PetForm)constructor.Invoke(new object[] { path, new Random(42), (Func<DateTime>)(() => today) });
        pet.Show();
        Application.DoEvents();
        return pet;
    }

    private static void CheckMenuAim()
    {
        var method = typeof(PetForm).Assembly.GetType("ThreeCats.MenuAim")
            .GetMethod("TowardsSubmenu", BindingFlags.NonPublic | BindingFlags.Static);
        Func<Point, Point, Point, Rectangle, bool> aim = (origin, previous, current, child) =>
            (bool)method.Invoke(null, new object[] { origin, previous, current, child });
        var start = new Point(100, 100);
        var right = new Rectangle(180, 55, 130, 130);
        var left = new Rectangle(-110, 55, 130, 130);
        Check(aim(start, new Point(124, 112), new Point(148, 129), right), "right-opening submenu keeps diagonal pointer travel");
        Check(aim(start, new Point(76, 112), new Point(52, 129), left), "left-opening submenu keeps diagonal pointer travel");
        Check(!aim(start, new Point(148, 129), new Point(130, 125), right), "returning toward the menu leaves the safe triangle");
        Check(!aim(start, new Point(115, 108), new Point(126, 150), right), "vertical travel to a different item leaves the safe triangle");
    }

    private static Form Greeting(PetForm pet) { return Field<Form>(pet, "greeting"); }
    private static string Costume(PetForm pet) { return Property(pet, "ActiveCostume").ToString(); }
    private static T Field<T>(PetForm pet, string name) { return (T)typeof(PetForm).GetField(name, Instance).GetValue(pet); }
    private static object Property(object target, string name) { return target.GetType().GetProperty(name, Instance).GetValue(target, null); }
    private static void Tick(PetForm pet) { typeof(PetForm).GetMethod("TickAnimation", Instance).Invoke(pet, null); }
    private static string[] Seen(string path)
    {
        return (string[])typeof(Settings).GetField("SeenGreetingDates").GetValue(Settings.Load(path)) ?? new string[0];
    }

    private static void Expect(DateTime date, string costume, string message)
    {
        var calendar = typeof(PetForm).Assembly.GetType("ThreeCats.CelebrationCalendar", true);
        var day = calendar.GetMethod("Describe", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { date });
        Check(Property(day, "Costume").ToString() == costume && (string)Property(day, "Message") == message,
            date.ToString("yyyy-MM-dd") + " selects " + costume + " and " + (message ?? "no greeting"));
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
        Console.WriteLine("PASS " + description);
    }
}
