using System.Globalization;
using System.Text;
using Loupedeck.Devices.Loupedeck2Devices;

namespace Loupedeck.LightCraftCTPlugin;

public sealed class WheelToolLightCraftZoom : WheelToolGeneric
{
    public WheelToolLightCraftZoom() : base("LightCraft · Zoom", "LightCraft", 1) { }
    protected override int GetButtonIndex(int x,int y) => 0;
    protected override void OnButtonDoubleClick(int index) { }
    protected override void OnStart() {
        base.OnStart();
        if (Plugin is LightCraftCTPlugin host) host.ZoomChanged += Redraw;
    }
    protected override void OnStop() {
        if (Plugin is LightCraftCTPlugin host) host.ZoomChanged -= Redraw;
        base.OnStop();
    }
    void Redraw() { if (IsStarted && !IsPaused) DrawDelayed(30); }
    protected override BitmapImage CreateImage() => Render((Plugin as LightCraftCTPlugin)?.Zoom);
    protected override BitmapImage CreateDemoImage() => Render(100);
    static BitmapImage Render(double? zoom) {
        using var svg=BitmapImage.FromSvg(DialSvg(zoom));
        return BitmapImage.FromArray(Convert.FromBase64String(svg.ToBitmapBase64String(240)));
    }
    internal static string DialSvg(double? zoom) {
        // Fit is a distinct mode. Each doubling of zoom occupies the same angle.
        bool fit=zoom==0, live=zoom!=null;
        double level=zoom>0 ? Math.Clamp(1+Math.Log2(zoom.Value/50),0.18,6) : 0;
        string label=!live ? "Offline" : fit ? "Fit" : zoom!.Value.ToString("0.#",CultureInfo.InvariantCulture)+"%";
        int size=label.Length switch { <=3=>64,4=>56,5=>48,6=>42,_=>36 };
        static string Pt(double step,double r) {
            double a=(126+48*step)*Math.PI/180;
            return FormattableString.Invariant($"{120+r*Math.Cos(a):0.##} {120+r*Math.Sin(a):0.##}");
        }
        static string Arc(double step) => $"M {Pt(0,108)} A108 108 0 {(step>3.75?1:0)} 1 {Pt(step,108)}";
        var s=new StringBuilder("""
        <svg xmlns="http://www.w3.org/2000/svg" width="240" height="240" viewBox="0 0 240 240">
        <defs>
        <linearGradient id="scale" gradientUnits="userSpaceOnUse" x1="10" y1="0" x2="230" y2="0"><stop stop-color="#597aff"/><stop offset="0.55" stop-color="#47bdff"/><stop offset="1" stop-color="#57ebcf"/></linearGradient>
        <radialGradient id="base"><stop stop-color="#101e2f"/><stop offset="1" stop-color="#020508"/></radialGradient>
        </defs><circle cx="120" cy="120" r="120" fill="url(#base)"/>
        """);
        s.Append($"<path d='{Arc(6)}' stroke='#233345' stroke-width='8' fill='none' stroke-linecap='round'/>");
        if(level>0) s.Append($"<path d='{Arc(level)}' stroke='url(#scale)' stroke-width='8' fill='none' stroke-linecap='round'/>");
        for(int i=0;i<=24;i++) {
            double v=i/4.0;
            var color=live && v<=level ? "#9bddff" : "#405568";
            s.Append($"<path d='M{Pt(v,96)} L{Pt(v,i%4==0?89:94)}' stroke='{color}' stroke-width='2' stroke-linecap='round'/>");
        }
        if(live) {
            var xy=Pt(level,108).Split(' ');
            s.Append($"<circle cx='{xy[0]}' cy='{xy[1]}' r='6' fill='#ffffff' stroke='#53caff' stroke-width='2'/>");
        }
        s.Append("<g fill='none' stroke='#79d6ff' stroke-width='3.5' stroke-linecap='round'><circle cx='117' cy='55' r='11'/><path d='M125 63l9 9'/></g>");
        s.Append($"<g text-anchor='middle' font-family='Segoe UI' font-weight='600'><text x='120' y='137' font-size='{size}' fill='#f4faff'>{label}</text>");
        s.Append("<text x='120' y='164' font-size='15' fill='#86c9ee'>Z O O M</text></g>");
        s.Append("<path d='M105 198v-8h8m14 0h8v8m0 7v8h-8m-14 0h-8v-8' fill='none' stroke='#a2bbcc' stroke-width='3' stroke-linejoin='round' stroke-linecap='round'/></svg>");
        return s.ToString();
    }
}

