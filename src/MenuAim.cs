using System;
using System.Drawing;
using System.Windows.Forms;

namespace ThreeCats
{
    internal sealed class MenuAim : IMessageFilter, IDisposable
    {
        private readonly ContextMenuStrip menu;
        private readonly Timer delay = new Timer { Interval = 280 };
        private ToolStripDropDownItem parent;
        private Point origin;
        private Point last;

        internal MenuAim(ContextMenuStrip menu)
        {
            this.menu = menu;
            menu.Opened += Opened;
            menu.Closed += Closed;
            delay.Tick += EndDelay;
        }

        private void Opened(object sender, EventArgs e) { Application.AddMessageFilter(this); }
        private void Closed(object sender, ToolStripDropDownClosedEventArgs e)
        {
            Application.RemoveMessageFilter(this);
            Reset();
        }

        private void Reset()
        {
            parent = null;
            delay.Stop();
        }

        public bool PreFilterMessage(ref Message message)
        {
            if (message.Msg != 0x0200)
            {
                if (message.Msg == 0x0201 || message.Msg == 0x0100) Reset();
                return false;
            }
            var point = Cursor.Position;
            if (message.HWnd != menu.Handle || !menu.Bounds.Contains(point))
            {
                Reset();
                return false;
            }
            var item = menu.GetItemAt(menu.PointToClient(point)) as ToolStripDropDownItem;
            if (item != null && item.HasDropDownItems && (item != parent || !delay.Enabled))
            {
                if (parent == null || item == parent || !parent.DropDown.Visible)
                {
                    parent = item;
                    origin = last = point;
                    delay.Stop();
                    return false;
                }
            }
            if (parent != null && parent.DropDown.Visible && item != parent &&
                TowardsSubmenu(origin, last, point, parent.DropDown.Bounds))
            {
                last = point;
                if (!delay.Enabled) delay.Start();
                return true;
            }
            Reset();
            return false;
        }

        internal static bool TowardsSubmenu(Point origin, Point previous, Point current, Rectangle child)
        {
            int edge = Math.Abs(child.Left - origin.X) < Math.Abs(child.Right - origin.X) ? child.Left : child.Right;
            int span = edge - origin.X;
            if (span == 0 || (current.X - previous.X) * span < 0) return false;
            double progress = (current.X - origin.X) / (double)span;
            if (progress <= 0 || progress > 1) return false;
            return current.Y >= origin.Y + (child.Top - 6 - origin.Y) * progress
                && current.Y <= origin.Y + (child.Bottom + 6 - origin.Y) * progress;
        }

        private void EndDelay(object sender, EventArgs e)
        {
            var item = menu.GetItemAt(menu.PointToClient(Cursor.Position));
            var open = parent;
            Reset();
            if (item == null || item == open || open == null) return;
            open.HideDropDown();
            if (!item.CanSelect || !item.Enabled) return;
            item.Select();
            var submenu = item as ToolStripDropDownItem;
            if (submenu != null && submenu.HasDropDownItems) submenu.ShowDropDown();
        }

        public void Dispose()
        {
            Application.RemoveMessageFilter(this);
            menu.Opened -= Opened;
            menu.Closed -= Closed;
            delay.Dispose();
        }
    }
}
