using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace ThreeCats
{
    public class CatWindow : Form
    {
        private readonly SpriteRenderer renderer = new SpriteRenderer();
        private double lookX;
        private double lookY;
        private static readonly Random blinkRandom = new Random();
        private double nextBlink;
        private double patStart = double.NegativeInfinity;
        private int idleFrameWidth;
        private Costume idleCostume;
        public int CatId { get; private set; }
        internal void SetScarf(bool worn)
        {
            if (renderer.WearScarf == worn) return;
            renderer.WearScarf = worn;
            idleFrameWidth = 0;
        }
        internal event Action ScreenChanged;

        public CatWindow(int catId)
        {
            CatId = catId;
            nextBlink = 2 + catId * 1.5 + blinkRandom.NextDouble();
            Text = Program.AppName;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= 0x80000 | 0x80 | 0x08000000;
                return parameters;
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x21) { message.Result = new IntPtr(3); return; }
            base.WndProc(ref message);
            if (message.Msg == 0x02E0 && ScreenChanged != null) ScreenChanged();
        }

        internal void Place(Point foot, int groupWidth, bool expanded, Costume costume)
        {
            Size frameSize = expanded ? DailyRenderer.FrameSize(groupWidth) : SpriteRenderer.CatFrameSize(groupWidth);
            Point offset = expanded ? DailyRenderer.FootOffset(groupWidth) : SpriteRenderer.CatFootOffset(groupWidth);
            int padding = CostumeRenderer.Padding(groupWidth, costume);
            frameSize.Width += padding * 2;
            frameSize.Height += padding * 2;
            var position = new Point(foot.X - offset.X - padding, foot.Y - offset.Y - padding);
            if (Size != frameSize) Size = frameSize;
            if (Location != position) Location = position;
        }

        internal void Pat(double time)
        {
            if (time - patStart < .38) return;
            patStart = time;
            nextBlink = time + 4 + blinkRandom.NextDouble() * 6;
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            idleFrameWidth = 0;
            base.OnVisibleChanged(e);
        }

        internal void Animate(Point cursor, int groupWidth, double elapsed, double musicMix, double energy, double time,
            DailyRoutine routine, DailyRenderer dailyRenderer, LiftRenderer liftRenderer,
            SpineDragon spineDragon, SpineDragonRenderer spineDragonRenderer, Costume costume, CostumeRenderer costumeRenderer, bool animationsEnabled)
        {
            if (!Visible) return;
            bool daily = routine.ActiveCat == CatId;
            bool dragon = spineDragon.ActiveCat == CatId;
            Size idleSize = SpriteRenderer.CatFrameSize(groupWidth);
            Point idleOffset = SpriteRenderer.CatFootOffset(groupWidth);
            Point offset = daily || dragon || liftRenderer != null ? DailyRenderer.FootOffset(groupWidth) : idleOffset;
            int padding = CostumeRenderer.Padding(groupWidth, costume);
            offset.Offset(padding, padding);
            double desiredX = Math.Max(-1, Math.Min(1, (cursor.X - Left - offset.X) / Math.Max(160, groupWidth * 0.55)));
            double headY = Top + offset.Y - idleOffset.Y + idleSize.Height * 0.29;
            double desiredY = Math.Max(-1, Math.Min(1, (cursor.Y - headY) / Math.Max(130, idleSize.Height * 0.8)));
            if (lookX != desiredX || lookY != desiredY) idleFrameWidth = 0;
            double follow = 1 - Math.Exp(-elapsed * 8);
            lookX += (desiredX - lookX) * follow;
            lookY += (desiredY - lookY) * follow;
            if (Math.Abs(desiredX - lookX) < .0005) lookX = desiredX;
            if (Math.Abs(desiredY - lookY) < .0005) lookY = desiredY;
            if (daily || dragon || liftRenderer != null) patStart = double.NegativeInfinity;
            double sincePat = time - patStart;
            double pat = Math.Max(0, Math.Min(1, Math.Min(sincePat / .12, (.38 - sincePat) / .19)));
            double blink = time - nextBlink;
            if (blink >= .26) nextBlink = time + 4 + blinkRandom.NextDouble() * 6;
            double lids = animationsEnabled ? Math.Max(0, Math.Min(1, Math.Min(blink / .09, (.26 - blink) / .13))) : 0;
            lids = Math.Max(lids, pat);

            // A layered window retains its last bitmap until the pose or size changes.
            bool still = !daily && !dragon && liftRenderer == null && musicMix == 0 && lids == 0
                && lookX == desiredX && lookY == desiredY;
            if (still && idleFrameWidth == groupWidth && idleCostume == costume) return;
            idleCostume = costume;
            idleFrameWidth = still ? groupWidth : 0;
            double tilt = animationsEnabled ? pat : 0;
            Bitmap frame;
            if (liftRenderer != null) frame = liftRenderer.Render(CatId, groupWidth, renderer.WearScarf);
            else if (daily) frame = dailyRenderer.Render(renderer, CatId, groupWidth, lookX, lookY, musicMix, energy, time, routine);
            else if (dragon)
            {
                Bitmap idle = spineDragon.Recovery > 0
                    ? renderer.RenderCat(CatId, groupWidth, lookX, lookY, musicMix, energy, time) : null;
                frame = spineDragonRenderer.Render(CatId, groupWidth, spineDragon, idle, renderer.WearScarf);
            }
            else frame = renderer.RenderCat(CatId, groupWidth, lookX, lookY, musicMix, energy, time, lids, tilt);
            if (costume != Costume.None)
            {
                CostumePose pose = SpriteRenderer.GetCostumePose(CatId, groupWidth, lookX, lookY, musicMix, energy, time, tilt);
                if (liftRenderer != null)
                {
                    pose = liftRenderer.GetCostumePose(CatId, groupWidth);
                    if (costume == Costume.SpringFestival && CatId != 1) pose = pose.InFrame(0, -groupWidth / 75f);
                }
                else if (daily) pose = dailyRenderer.GetCostumePose(CatId, groupWidth, routine, pose);
                else if (dragon) pose = spineDragonRenderer.GetCostumePose(CatId, groupWidth, spineDragon, pose);
                frame = costumeRenderer.Render(CatId, frame, groupWidth, costume, pose, renderer.WearScarf);
            }
            Native.Present(Handle, frame, Location);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) renderer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class QueuePreview : Form
    {
        private readonly SpriteRenderer renderer = new SpriteRenderer();
        private Bitmap emptyFrame;
        private int emptyWidth;
        private Costume emptyCostume;

        internal void SetScarf(bool worn)
        {
            if (renderer.WearScarf == worn) return;
            renderer.WearScarf = worn;
            emptyWidth = 0;
        }

        internal QueuePreview()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x20;
                return parameters;
            }
        }

        internal void ShowTarget(CatLayout layout, int catId, bool ready, double musicMix, double energy, double time,
            Costume costume, CostumeRenderer wardrobe)
        {
            if (!ready && layout.Queue.Count > 0) { Hide(); return; }
            Bitmap frame;
            int padding = CostumeRenderer.Padding(layout.Width, costume);
            Point foot = ready ? layout.TailPosition : layout.Anchor;
            if (ready)
                frame = PreviewCat(catId, layout.Width, musicMix, energy, time, costume, wardrobe);
            else
            {
                if (emptyFrame == null || emptyWidth != layout.Width || emptyCostume != costume)
                {
                    if (emptyFrame != null) emptyFrame.Dispose();
                    Size size = SpriteRenderer.CatFrameSize(layout.Width);
                    emptyFrame = new Bitmap(size.Width + layout.Spacing * 2 + padding * 2,
                        size.Height + padding * 2, PixelFormat.Format32bppPArgb);
                    using (var graphics = Graphics.FromImage(emptyFrame))
                        for (int id = 0; id < 3; id++)
                            graphics.DrawImageUnscaled(PreviewCat(id, layout.Width, 0, 0, 0, costume, wardrobe), id * layout.Spacing, 0);
                    emptyWidth = layout.Width;
                    emptyCostume = costume;
                }
                frame = emptyFrame;
            }
            Point offset = SpriteRenderer.CatFootOffset(layout.Width);
            Size = frame.Size;
            Location = new Point(foot.X - offset.X - padding, foot.Y - offset.Y - padding);
            if (!Visible) Show();
            Native.Present(Handle, frame, Location, ready ? (byte)120 : (byte)55);
        }

        private Bitmap PreviewCat(int cat, int width, double musicMix, double energy, double time,
            Costume costume, CostumeRenderer wardrobe)
        {
            Bitmap frame = renderer.RenderCat(cat, width, 0, 0, musicMix, energy, time);
            if (costume == Costume.None) return frame;
            var pose = SpriteRenderer.GetCostumePose(cat, width, 0, 0, musicMix, energy, time, 0);
            return wardrobe.Render(cat, frame, width, costume, pose, cat == 1 && renderer.WearScarf);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                renderer.Dispose();
                if (emptyFrame != null) emptyFrame.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
