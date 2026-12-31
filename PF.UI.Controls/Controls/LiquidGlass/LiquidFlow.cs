using System;
using System.Windows;

namespace PF.UI.Controls;

/// <summary>
///     某一时刻水滴的样子：三块圆角矩形平滑合并成一片，对应着色器的 A、B、C。C 两头总是半圆，用作脖子、水珠或水桥。
///     不用的块放在别的块里面，或者大小为 0。Merge 是合并范围，0 不融合；Motion 是流动的程度，停下时 0，流动中间最大到 1。
/// </summary>
internal readonly record struct LiquidState(Rect A, double RadiusA, Rect B, double RadiusB, Rect C, double Merge, double Motion)
{
    /// <summary>
    ///     其实只有 A 一块，着色器可以少算两块。要看位置，不能只看 Merge 是不是 0：搭桥的第一帧 Merge 是 0，但有两块。
    /// </summary>
    public bool IsSingle => A == B && RadiusA == RadiusB && C.Width <= 0 && Merge <= 0;
}

/// <summary>流动期间预留的范围，和这期间最大的合并范围。绘图层按它定大小，整段动画只定一次，不用每帧重新分配。</summary>
internal readonly record struct LiquidReserve(Rect Area, double Merge)
{
    public static LiquidReserve None { get; } = new(Rect.Empty, 0);
}

/// <summary>各种 <see cref="LiquidMotion" /> 的形状变化。只有算式，不碰界面。</summary>
/// <remarks>
///     每种动效都从“三块都在旧位置”开始，到“三块都在新位置”结束，所以起止两端外形不跳。
///     两块重叠时合并会让外形胀大，所以合并范围在开头和结尾都收到 0。
/// </remarks>
internal static class LiquidFlow
{
    private const int KindCount = 5;

    /// <summary>选这次要用的动效；随机时不与上一次相同。</summary>
    public static LiquidMotion Pick(LiquidMotion setting, LiquidMotion last)
    {
        if (setting != LiquidMotion.Random)
        {
            return setting;
        }

        if (last == LiquidMotion.Random)
        {
            return (LiquidMotion) (1 + Random.Shared.Next(KindCount));
        }

        return (LiquidMotion) (1 + ((int) last - 1 + 1 + Random.Shared.Next(KindCount - 1)) % KindCount);
    }

    /// <summary>停在 <paramref name="rect" /> 上的样子。</summary>
    public static LiquidState Rest(Rect rect, double radius) => new(rect, radius, rect, radius, At(Center(rect), 0, 0), 0, 0);

    /// <summary>时间走到 <paramref name="t" />（0～1）时的样子，各段的快慢在各个动效里定。</summary>
    public static LiquidState At(LiquidMotion motion, Rect from, double fromRadius, Rect to, double toRadius, double t)
    {
        if (t >= 1)
        {
            return Rest(to, toRadius);
        }

        var travel = Center(to) - Center(from);
        // 脖子、水桥和拉长都是横平竖直的，斜着走（日历、指针时钟）会出现台阶，换成沿直线飞过去的两种
        if (Math.Min(Math.Abs(travel.X), Math.Abs(travel.Y)) > Math.Min(to.Width, to.Height) * 0.4)
        {
            motion = motion is LiquidMotion.Split or LiquidMotion.Beads ? LiquidMotion.Beads : LiquidMotion.Condense;
        }

        var path = new Path(from, to, Math.Abs(travel.Y) > Math.Abs(travel.X), Lerp(fromRadius, toRadius, t));
        return motion switch
        {
            LiquidMotion.Stretch => Stretch(path, t),
            LiquidMotion.Beads => Beads(path, t),
            LiquidMotion.Condense => Condense(path, t),
            LiquidMotion.Bridge => Bridge(path, t),
            _ => Split(path, t)
        } with { Motion = Math.Sin(Math.PI * t) };
    }

    /// <summary>从被打断时的样子过渡到新的动效，<paramref name="k" /> 是新动效所占的比例。</summary>
    public static LiquidState Blend(in LiquidState a, in LiquidState b, double k) => new(
        Lerp(a.A, b.A, k), Lerp(a.RadiusA, b.RadiusA, k), Lerp(a.B, b.B, k), Lerp(a.RadiusB, b.RadiusB, k),
        Lerp(a.C, b.C, k), Lerp(a.Merge, b.Merge, k), Lerp(a.Motion, b.Motion, k));

    public static LiquidState Offset(in LiquidState state, Vector delta) => state with
    {
        A = Rect.Offset(state.A, delta), B = Rect.Offset(state.B, delta), C = Rect.Offset(state.C, delta)
    };

    /// <summary>从 <paramref name="start" /> 流到 <paramref name="to" /> 途中要用到的范围。</summary>
    public static LiquidReserve Reserve(in LiquidState start, Rect from, Rect to)
    {
        var area = Rect.Union(Rect.Union(from, to), Rect.Union(start.A, start.B));
        // 果冻、凝珠到位时会过头 3 px 再弹回来
        area.Inflate(4, 4);
        return new LiquidReserve(area, Math.Max(start.Merge, Math.Min(to.Width, to.Height) * MaxMerge));
    }

    /// <summary>各种动效里合并范围占目标较窄一边的比例，最大的是搭桥。</summary>
    private const double MaxMerge = 0.7;

    private readonly record struct Path(Rect From, Rect To, bool Vertical, double Radius)
    {
        /// <summary>目标较窄的一边，水滴粗细都按它算。</summary>
        public double Size => Math.Min(To.Width, To.Height);
    }

    // ─── 各种动效 ─────────────────────────────────────────────────────

    private static LiquidState Split(Path path, double t)
    {
        var (from, to, vertical, radius) = path;

        // 头滴：先快后慢，四分之三处到位；途中垂直于前进方向的那一边收窄，到位后再摊开
        var squeeze = Math.Sin(Math.PI * Math.Min(t / 0.9, 1));
        var head = Scale(Lerp(from, to, EaseOut(t / 0.75)), vertical, 1 - (vertical ? 0.4 : 0.22) * squeeze, 1);

        // 尾滴：先缩小，拉到一半才跟上，最后藏进头滴里
        var shrink = Smooth(t / 0.45);
        var tail = Lerp(from, Scale(to, vertical, vertical ? 0.22 : 0.45, 0.5), shrink);
        tail = MoveTo(tail, Center(Lerp(from, to, Smooth((t - 0.22) / 0.72))));

        // 脖子：连着两块的中心，越来越细，t = 0.55 时断开
        var thickness = path.Size * 0.8 * (1 - Smooth(t / 0.55));
        var neck = thickness > 0.5 ? Link(Center(head), Center(tail), vertical, thickness) : At(Center(head), 0, 0);

        return new LiquidState(head, Lerp(radius, Round(head), squeeze), tail, Lerp(radius, Round(tail), shrink), neck,
            path.Size * 0.6 * Fade(t, 0.3, 0.65), 0);
    }

    private static LiquidState Stretch(Path path, double t)
    {
        var (from, to, vertical, radius) = path;

        // 朝前的一边先走，朝后的一边慢半拍，中间就拉成一长条；越长越细，像体积不变
        var lead = Lerp(from, to, EaseOut(t / 0.55));
        var trail = Lerp(from, to, Smooth((t - 0.18) / 0.6));
        var body = Rect.Union(lead, trail);
        var length = vertical ? body.Height : body.Width;
        var rest = vertical ? Lerp(from.Height, to.Height, t) : Lerp(from.Width, to.Width, t);
        var thin = Math.Max(vertical ? 0.2 : 0.55, Math.Pow(rest / Math.Max(length, 1), vertical ? 1.1 : 0.45));

        // 到位后来回弹一下
        var bounce = t > 0.72 ? Math.Sin((t - 0.72) / 0.28 * Math.PI * 2) * (1 - (t - 0.72) / 0.28) : 0;
        body = Scale(body, vertical, thin * (1 - 0.06 * Math.Abs(bounce)), 1);
        body = Grow(body, vertical, bounce * 3);

        var r = Lerp(radius, Round(body), 1 - thin);
        return new LiquidState(body, r, body, r, At(Center(body), 0, 0), 0, 0);
    }

    private static LiquidState Beads(Path path, double t)
    {
        var (from, to, vertical, radius) = path;
        var size = path.Size;

        // 三颗依次出发；第一颗到位后边等边长大，后两颗撞进去
        var gather = Smooth((t - 0.42) / 0.5);
        var first = Lerp(Lerp(from, At(Center(from), size * 0.9), Smooth(t / 0.3)), to, gather);
        first = MoveTo(first, Center(Lerp(from, to, EaseInOut(t / 0.55))));
        var second = Bead(size * 0.68, 0.1, 0.62);
        var third = Bead(size * 0.5, 0.2, 0.68);

        return new LiquidState(first, Lerp(radius, Round(first), Smooth(t / 0.3) * (1 - gather)),
            second, Lerp(radius, Round(second), Smooth(t / 0.3)), third, size * 0.45 * Fade(t, 0.25, 0.75), 0);

        Rect Bead(double diameter, double start, double duration) => MoveTo(
            Lerp(from, At(Center(from), diameter), Smooth(t / 0.3)),
            Center(Lerp(from, to, EaseInOut((t - start) / duration))));
    }

    private static LiquidState Condense(Path path, double t)
    {
        var (from, to, vertical, radius) = path;

        // 缩成一颗，飞行时顺着方向拉长，落下时摊开并略微过头
        var ball = At(Center(from), path.Size * 0.85);
        var shrink = Smooth(t / 0.32);
        var spread = BackOut((t - 0.52) / 0.48);
        var flight = Math.Clamp((t - 0.16) / 0.5, 0, 1);
        var body = Lerp(Lerp(from, ball, shrink), to, Math.Min(spread, 1));
        body = MoveTo(body, Center(Lerp(from, to, EaseInOut(flight))));
        var speed = Math.Sin(Math.PI * flight);
        body = Scale(body, vertical, 1 - 0.25 * speed * shrink, 1 + 0.7 * speed * shrink);
        body = Grow(body, vertical, Math.Max(spread - 1, 0) * 30);

        var r = Lerp(radius, Round(body), shrink * (1 - Math.Clamp(spread, 0, 1)));
        return new LiquidState(body, r, body, r, At(Center(body), 0, 0), 0, 0);
    }

    private static LiquidState Bridge(Path path, double t)
    {
        var (from, to, vertical, radius) = path;
        var size = path.Size;

        // 桥的前端先搭到新一项，水流得差不多了后端再收过去
        var front = Center(Lerp(from, to, EaseOut(t / 0.4)));
        var back = Center(Lerp(from, to, Smooth((t - 0.5) / 0.42)));
        var thickness = size * 0.38 * Math.Min(1, Math.Min(t / 0.12, (1 - t) / 0.15));

        // 新一头从桥的前端长大，旧一头流空后跟着桥的后端走
        var fill = Smooth((t - 0.22) / 0.62);
        var drain = Smooth((t - 0.08) / 0.55);
        var target = MoveTo(Lerp(At(front, size * 0.38), to, fill), front);
        var source = MoveTo(Lerp(from, At(back, size * 0.3), drain), back);

        return new LiquidState(target, Lerp(Round(target), radius, fill), source, Lerp(radius, Round(source), drain),
            Link(front, back, vertical, Math.Max(thickness, 0)), size * 0.7 * Fade(t, 0.2, 0.7), 0);
    }

    // ─── 工具 ─────────────────────────────────────────────────────────

    public static Point Center(Rect rect) => new(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);

    /// <summary>两头收到 0 的淡入淡出：in 之前升到 1，out 之后降回 0。</summary>
    private static double Fade(double t, double fadeIn, double fadeOut) => Smooth(t / fadeIn) * (1 - Smooth((t - fadeOut) / (1 - fadeOut)));

    public static double Smooth(double x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }

    private static double EaseOut(double x) => 1 - Math.Pow(1 - Math.Clamp(x, 0, 1), 3);

    private static double EaseInOut(double x)
    {
        x = Math.Clamp(x, 0, 1);
        return x < 0.5 ? 4 * x * x * x : 1 - Math.Pow(2 - 2 * x, 3) / 2;
    }

    /// <summary>冲过 1 再退回来，最多过头约一成。</summary>
    private static double BackOut(double x)
    {
        x = Math.Clamp(x, 0, 1) - 1;
        return 1 + 2.7 * x * x * x + 1.7 * x * x;
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static Rect Lerp(Rect a, Rect b, double t) => new(
        Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t), Math.Max(0, Lerp(a.Width, b.Width, t)), Math.Max(0, Lerp(a.Height, b.Height, t)));

    /// <summary>完全变圆时的圆角。</summary>
    private static double Round(Rect rect) => Math.Min(rect.Width, rect.Height) / 2;

    private static Rect At(Point center, double diameter) => At(center, diameter, diameter);

    private static Rect At(Point center, double width, double height) => new(center.X - width / 2, center.Y - height / 2, width, height);

    private static Rect MoveTo(Rect rect, Point center) => At(center, rect.Width, rect.Height);

    /// <summary>连着两点的一条。</summary>
    private static Rect Link(Point a, Point b, bool vertical, double thickness)
    {
        var middle = new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2);
        return vertical ? At(middle, thickness, Math.Abs(a.Y - b.Y) + thickness) : At(middle, Math.Abs(a.X - b.X) + thickness, thickness);
    }

    /// <summary>以中心为准缩放：across 是垂直于前进方向的比例，along 是沿前进方向的比例。</summary>
    private static Rect Scale(Rect rect, bool vertical, double across, double along) =>
        At(Center(rect), rect.Width * (vertical ? across : along), rect.Height * (vertical ? along : across));

    /// <summary>沿前进方向两头各伸长几个像素，负数是缩短。</summary>
    private static Rect Grow(Rect rect, bool vertical, double pixels) => At(Center(rect),
        Math.Max(0, rect.Width + (vertical ? 0 : pixels * 2)), Math.Max(0, rect.Height + (vertical ? pixels * 2 : 0)));
}
