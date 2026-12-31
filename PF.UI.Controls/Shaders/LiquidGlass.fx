// 液态玻璃像素着色器（ps_3_0）。改完运行同目录的 build-shader.ps1 重新生成 LiquidGlass.ps。
//
// 输入是“玻璃背后的画面”，输出是玻璃本体加投影。玻璃的形状是三个圆角矩形的平滑合并：
// A、B、C，靠它们的位置和大小变化做出拉断、搭桥、汇聚等动效。不用的块放进别的块里，或收到 0。
//
// 长度单位都是 WPF 的设备无关像素（DIP），坐标原点在元素左上角。寄存器编号与 LiquidGlassEffect.cs 一致。

sampler2D Backdrop : register(s0);

float2 ElementSize : register(c0);  // 整个元素的大小（玻璃 + 四周留给投影的宽度）
float4 BoxA        : register(c1);  // 圆角矩形 A：中心 xy，半宽、半高 zw
float4 BoxB        : register(c2);  // 圆角矩形 B
float4 Shape       : register(c3);  // A 的圆角，B 的圆角，合并范围（0 = 不融合），边缘弧面的宽度
float4 Optics      : register(c4);  // 折射位移，色散比例，高光强度，投影强度
float4 Finish      : register(c5);  // 投影淡出范围，投影下移，饱和度，外沿描暗强度
float4 Tint        : register(c6);  // 盖在背景上面的着色，A 是浓度
float4 FillTop     : register(c7);  // 垫在背景下面的底色（背景透明的地方露出来），上缘；A 是底色的不透明度
float4 FillBottom  : register(c8);  // 同上，下缘；A 不用
float4 PixelStep   : register(c9);  // WPF 填入：相邻两个屏幕像素的 uv 差（ddx.xy, ddy.xy）
float4 BoxC        : register(c10); // 圆角矩形 C，两头总是半圆：脖子、水珠或水桥
float4 Ink         : register(c11); // 背景里的文字换成这个颜色，A 是程度，0 不换
float4 InkSource   : register(c12); // 文字原来的颜色，A 不用
float  Blocks      : register(c13); // 1 = 只有 A 一块，B、C 不看；3 = 三块合并。不能用合并范围为 0 来判断，搭桥的第一帧就是 0

// 圆角矩形：xy 是边线的外法线，z 是有向距离（内部为负）
float3 RoundedBox(float2 p, float4 box, float radius)
{
    float  r      = min(radius, min(box.z, box.w));
    float2 o      = p - box.xy;
    float2 q      = abs(o) - box.zw + r;
    float2 corner = max(q, 0);
    float  len    = length(corner);
    float  d      = len + min(max(q.x, q.y), 0) - r;
    float2 n      = len > 0.001 ? corner / max(len, 0.001) : (q.x > q.y ? float2(1, 0) : float2(0, 1));
    return float3(n * (o >= 0 ? 1 : -1), d);
}

// 平滑合并。法线按同样的权重混合，正好是合并后距离场的梯度
float3 SmoothUnion(float3 a, float3 b)
{
    float  k = max(Shape.z, 0.001);
    float  h = saturate(0.5 + 0.5 * (b.z - a.z) / k);
    float3 m = lerp(b, a, h);
    return float3(m.xy, m.z - k * h * (1 - h));
}

float3 Merge(float2 p)
{
    float3 m = RoundedBox(p, BoxA, Shape.x);
    [branch]
    if (Blocks > 1)
    {
        m = SmoothUnion(m, RoundedBox(p, BoxC, 10000));
        m = SmoothUnion(m, RoundedBox(p, BoxB, Shape.y));
        m.xy /= max(length(m.xy), 0.001);
    }
    return m;
}

// 分支里不能用 tex2D（它要求导数），背景没有多级纹理，直接取第 0 级结果一样
float4 Sample(float2 p)
{
    return tex2Dlod(Backdrop, float4(p / ElementSize, 0, 0));
}

// 玻璃本体的颜色（预乘透明度），d 是到边线的距离，n 是外法线。底色不透明时整块都不透明
float4 Glass(float2 p, float2 n, float d)
{
    // 弧面不能比圆角宽，否则四条边的弧面在角上相交，会出现一条折痕
    float  bezel = max(min(Shape.w, max(min(Shape.x, min(BoxA.z, BoxA.w)), min(Shape.y, min(BoxB.z, BoxB.w)))), 0.5);
    float  u     = saturate(1 + d / bezel);
    float  u2    = u * u;

    // 取到的是预乘透明度的颜色，透明的部分补上底色
    // text、alpha 是三种颜色各自的亮度和透明度，在分支里就拼好：拿到分支外面再拼，
    // d3dcompiler_47 会把红色的透明度取错分量（编译后的字节码里看得到），文字会带上红边
    float4 green = 0;
    float3 text  = 0;
    float3 alpha = 0;
    [branch]
    if (u * Optics.x > 0)
    {
        // 弧面剖面取 y = (1 - u^4)^(1/4)，u 从内侧的 0 到边线的 1。
        // 由斜率得到入射角，再按折射率 1.5 算偏折；除以边线处的偏折，使折射参数就是最大位移。
        // 入射角、折射角的正弦余弦代进去约掉公因子后就是下面这个式子：a 是斜率的分子，b 是分母
        float a    = u2 * u;
        float k    = max(1 - u2 * u2, 0);
        float b    = sqrt(k * sqrt(k));
        float c    = sqrt(1.25 * a * a + 2.25 * b * b);
        float bend = a * (c - b) / (b * c + a * a) / 1.118;

        // 凸面玻璃把光线折向中间，所以边上看到的是更靠里的内容
        float2 shift = n * bend * Optics.x;
        green = Sample(p - shift);
        float4 red  = Sample(p - shift * (1 - Optics.y));
        float4 blue = Sample(p - shift * (1 + Optics.y));
        text  = float3(red.r, green.g, blue.b);
        alpha = float3(red.a, green.a, blue.a);
    }
    else
    {
        // 中间是平的，三种颜色取同一处
        green = Sample(p);
        text  = green.rgb;
        alpha = green.aaa;
    }

    float  top    = min(BoxA.y - BoxA.w, BoxB.y - BoxB.w);
    float  bottom = max(BoxA.y + BoxA.w, BoxB.y + BoxB.w);
    float3 fill   = lerp(FillTop.rgb, FillBottom.rgb, saturate((p.y - top) / max(bottom - top, 1)));

    [branch]
    if (Ink.a > 0)
    {
        // 文字换色：只换和原色接近的像素，所以彩色图标和图片不变。半透明的边缘按比例比较，笔画边上不留旧颜色
        float match = saturate(2.5 - 8 * length(green.rgb - InkSource.rgb * green.a) / max(green.a, 0.1));
        text = lerp(text, Ink.rgb * alpha, Ink.a * match);
    }

    // 底色透明时，没有文字的地方跟着透明，露出真正的背后；文字的笔画照样盖住
    float3 color = text + fill * FillTop.a * (1 - alpha);
    float  solid = FillTop.a + green.a * (1 - FillTop.a);
    float  gray  = dot(color, float3(0.299, 0.587, 0.114));
    color = clamp(lerp(gray.xxx, color, Finish.z), 0, solid);
    color = lerp(color, Tint.rgb, Tint.a);
    solid = lerp(solid, 1, Tint.a);

    // 高光：光从左上来，左上和右下两侧的边最亮，另加弧面内侧一圈很淡的亮边
    float facing = dot(n, float2(-0.6, -0.8));
    float glint  = facing * facing;
    float rim    = saturate(1 + (d + 0.5) / 1.5);
    float light  = Optics.z * (rim * (0.25 + 0.75 * glint) + u2 * u2 * (0.05 + 0.2 * glint));
    float  edge  = Finish.w * saturate(1 + d) * (1 - 0.6 * glint);
    float4 glass = float4(color * (1 - edge), solid + (1 - solid) * edge);
    return glass + (1 - glass) * saturate(light);
}

// 元素范围里大半是投影外的空白，玻璃里大半是没有弯折的中间部分，所以分区域算，用不上的跳过
float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 p      = uv * ElementSize;
    float3 m      = Merge(p);
    float  d      = m.z;
    float  pixel  = max(length(PixelStep.xy * ElementSize), 0.05);
    float  cover  = saturate(0.5 - d / pixel);
    float4 result = 0;

    // 投影：向下偏移，在给定范围内淡出。玻璃里面不用算，离边线比“淡出范围 + 下移”还远的地方一定没有
    [branch]
    if (cover < 1 && d < Finish.x + Finish.y + 1)
    {
        float s    = Merge(p - float2(0, Finish.y)).z;
        float fade = saturate(1 - s / max(Finish.x, 1));
        result.a   = Optics.w * 0.35 * fade * fade * (1 - cover);
    }

    [branch]
    if (cover > 0)
    {
        result += Glass(p, m.xy, d) * cover;
    }

    return result;
}
