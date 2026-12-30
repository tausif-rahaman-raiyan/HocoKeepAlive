using System.Drawing;

namespace HocoKeepAlive.UI;

public sealed partial class MainForm
{
    private readonly ToolTip _navigationToolTips = new()
    {
        AutomaticDelay = 250,
        AutoPopDelay = 5000,
        InitialDelay = 350,
        ReshowDelay = 100
    };

    private bool _compactNavigation;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_sidebarPanel is null || _navButtons is null || _navButtons.Count == 0)
            return;

        ApplyResponsiveShell();
    }

    private void ApplyResponsiveShell()
    {
        if (_sidebarPanel is null || _navButtons is null || _navButtons.Count == 0)
            return;

        float scale = Math.Max(1f, DeviceDpi / 96f);
        bool compact = ClientSize.Width / scale < 1020;
        int expandedWidth = (int)Math.Round(236 * scale);
        int compactWidth = (int)Math.Round(76 * scale);

        if (_compactNavigation == compact && _sidebarPanel.Width == (compact ? compactWidth : expandedWidth))
            return;

        _compactNavigation = compact;
        _sidebarPanel.Width = compact ? compactWidth : expandedWidth;

        foreach (Button button in _navButtons)
        {
            string page = button.Tag as string ?? button.Text.Trim();
            button.Location = new Point((int)Math.Round((compact ? 10 : 12) * scale),
                button.Location.Y);
            button.Size = new Size((int)Math.Round((compact ? 56 : 212) * scale),
                (int)Math.Round(42 * scale));
            button.Text = compact ? GetCompactNavigationText(page) : "   " + page;
            button.TextAlign = compact ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
            button.Font = new Font("Segoe UI", compact ? 10F : 9F,
                compact ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
            _navigationToolTips.SetToolTip(button, compact ? page : string.Empty);
            button.AccessibleName = page;
            button.AccessibleDescription = compact ? page + " page" : null;
        }

        foreach (Control control in GetDescendants(_sidebarPanel))
        {
            if (control is Label label)
                label.Visible = !compact;

            if (control is PictureBox picture)
            {
                if (compact)
                {
                    picture.Location = new Point(
                        Math.Max(0, (_sidebarPanel.Width - picture.Width) / 2),
                        picture.Parent is Panel parent && parent.Height < (int)Math.Round(100 * scale)
                            ? (int)Math.Round(20 * scale)
                            : Math.Max(0, (picture.Parent?.Height ?? picture.Height) / 2 - picture.Height / 2));
                }
                else
                {
                    bool isBrandIcon = picture.Parent?.Controls.OfType<Label>()
                        .Any(label => label.Text == "HOCO KeepAlive") == true;
                    picture.Location = isBrandIcon
                        ? new Point((int)Math.Round(16 * scale), (int)Math.Round(20 * scale))
                        : new Point((int)Math.Round(10 * scale), (int)Math.Round(14 * scale));
                }
            }
        }

        _sidebarPanel.PerformLayout();
    }

    private static string GetCompactNavigationText(string page) => page switch
    {
        "Dashboard" => "⌂",
        "Audio Devices" => "AD",
        "Smart Controls" => "SC",
        "Call Protection" => "CP",
        "Activity" => "A",
        "Settings" => "⚙",
        "About & Updates" => "i",
        _ => page.Length > 2 ? page[..2].ToUpperInvariant() : page
    };

    private static IEnumerable<Control> GetDescendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (Control nested in GetDescendants(child))
                yield return nested;
        }
    }
}
