// 液态玻璃像素着色器（ps_3_0）。改完运行同目录的 build-shader.ps1 重新生成 LiquidGlass.ps。
//
// 输入是“玻璃背后的画面”（已经模糊过），四周比玻璃多出 Pad；输出是玻璃本体加投影。
// 长度单位都是 WPF 的设备无关像素（DIP），坐标原点在玻璃中心。

sampler2D Backdrop : register(s0);

float2 ElementSize : register(c0);  // 整个元素的大小（玻璃 + 四周的 Pad）
float  Pad         : register(c1);  // 玻璃四周多取的宽度，给模糊和投影用
float  Radius      : register(c2);  // 圆角，超过短边一半时就是胶囊
float  Bezel       : register(c3);  // 边缘弧面的宽度，折射只发生在这一圈
float  Refraction  : register(c4);  // 最外沿的折射位移；0 = 平板玻璃
float  Dispersion  : register(c5);  // 色散：红、蓝光的位移相对绿光的增减比例
float  Highlight   : register(c6);  // 边缘高光强度 0～1
float  Shadow      : register(c7);  // 投影强度 0～1
float4 Tint        : register(c8);  // 玻璃着色，A 是着色浓度
float4 PixelStep   : register(c9);  // WPF 填入：相邻两个屏幕像素的 uv 差（ddx.xy, ddy.xy）

// 圆角矩形的有向距离：内部为负，边线上为 0
float RoundedBox(float2 p, float2 halfSize, float r)
{
    float2 q = abs(p) - halfSize + r;
    return length(max(q, 0)) + min(max(q.x, q.y), 0) - r;
}

float4 Sample(float2 p)
{
    // 玻璃靠近背景边界时会取到界外的透明像素，除以 alpha 还原颜色，避免边上发黑
    float4 c = tex2D(Backdrop, p / ElementSize + 0.5);
    return float4(c.rgb / max(c.a, 0.004), c.a);
}

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 p        = (uv - 0.5) * ElementSize;
    float2 halfSize = ElementSize * 0.5 - Pad;
    float  r        = min(Radius, min(halfSize.x, halfSize.y));
    // 弧面不能比圆角宽，否则四条边的弧面在角上相交，会出现一条折痕
    float  bezel    = max(min(Bezel, r), 0.5);

    float  d     = RoundedBox(p, halfSize, r);
    float  pixel = max(length(PixelStep.xy * ElementSize), 0.05);
    float  cover = saturate(0.5 - d / pixel);

    // 边线的外法线
    float2 q      = abs(p) - halfSize + r;
    float2 corner = max(q, 0);
    float  len    = length(corner);
    float2 n      = len > 0.001 ? corner / max(len, 0.001) : (q.x > q.y ? float2(1, 0) : float2(0, 1));
    n *= p >= 0 ? 1 : -1;

    // 弧面剖面取 y = (1 - u^4)^(1/4)，u 从内侧的 0 到边线的 1。
    // 由斜率得到入射角，再按折射率 1.5 算偏折；除以边线处的偏折，使 Refraction 就是最大位移。
    float u    = saturate(1 + d / bezel);
    float u2   = u * u;
    float u3   = u2 * u;
    float k    = max(1 - u2 * u2, 0);
    float sinI = u3 / sqrt(max(u3 * u3 + k * sqrt(k), 1e-6));
    float sinR = sinI / 1.5;
    float cosI = sqrt(max(1 - sinI * sinI, 0));
    float cosR = sqrt(1 - sinR * sinR);
    float bend = (sinI * cosR - cosI * sinR) / (cosI * cosR + sinI * sinR) / 1.118;

    // 凸面玻璃把光线折向中间，所以边上看到的是更靠里的内容
    float2 shift = n * bend * Refraction;
    float4 red   = Sample(p - shift * (1 - Dispersion));
    float4 green = Sample(p - shift);
    float4 blue  = Sample(p - shift * (1 + Dispersion));
    float3 color = float3(red.r, green.g, blue.b);

    // 略微提高饱和度，模糊之后颜色不发灰；背后是空的地方直接用着色
    float  gray = dot(color, float3(0.299, 0.587, 0.114));
    color = saturate(lerp(gray.xxx, color, 1.2));
    color = lerp(Tint.rgb, lerp(color, Tint.rgb, Tint.a), green.a);

    // 高光：光从左上来，左上和右下两侧的边最亮，另加弧面内侧一圈很淡的亮边
    float  facing = dot(n, float2(-0.6, -0.8));
    float  glint  = facing * facing;
    float  rim    = saturate(1 + (d + 0.5) / 1.5);
    float  inner  = u2 * u2;
    float  light  = Highlight * (rim * (0.25 + 0.75 * glint) + inner * (0.05 + 0.2 * glint));
    color += (1 - color) * saturate(light);

    // 投影：向下偏 4，在 Pad 以内淡出
    float  s      = RoundedBox(p - float2(0, 4), halfSize, r);
    float  fade   = saturate(1 - s / 20);
    float  shadow = Shadow * 0.35 * fade * fade * (1 - cover);

    return float4(color * cover, cover + shadow);
}
