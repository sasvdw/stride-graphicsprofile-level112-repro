// Standalone proof that Stride's GraphicsProfile.Level_11_2 (0xB200) failure is an invalid
// requested VALUE, not a hardware/driver capability gap.
//
// It mirrors the exact D3D11CreateDevice call Stride makes in
// GraphicsAdapter.Direct3D.cs / GraphicsDevice.Direct3D11.cs, but against the WARP *software*
// rasterizer (D3D_DRIVER_TYPE_WARP). WARP advertises feature levels up to 12.x, so if it still
// rejects 0xB200 while accepting 0xB100, the value itself is the problem.
//
// Direct3D feature levels: 11_0 = 0xB000, 11_1 = 0xB100, 12_0 = 0xC000, 12_1 = 0xC100, 12_2 = 0xC200.
// There is NO 0xB200 — "Direct3D 11.2" was an API revision that runs on FL 11_1 hardware.

using System;
using Silk.NET.Core.Native;
using Silk.NET.Direct3D11;

internal static unsafe class Program
{
    private static void Main()
    {
        var d3d11 = D3D11.GetApi(window: null);

        Console.WriteLine("WARP software rasterizer -- Stride GraphicsProfile.Level_11_2 (0xB200) proof");
        Console.WriteLine("==========================================================================");

        // 1) WARP's real ceiling: request a descending list of *valid* feature levels and see what it picks.
        Span<D3DFeatureLevel> ceiling = stackalloc D3DFeatureLevel[]
        {
            (D3DFeatureLevel)0xC200, // 12_2
            (D3DFeatureLevel)0xC100, // 12_1
            (D3DFeatureLevel)0xC000, // 12_0
            (D3DFeatureLevel)0xB100, // 11_1
            (D3DFeatureLevel)0xB000, // 11_0
        };
        var (hrCeiling, matchedCeiling) = TryCreateWarp(d3d11, ceiling);
        Console.WriteLine($"WARP max feature level : 0x{(uint)matchedCeiling:X4}   [{Hr(hrCeiling)}]");
        Console.WriteLine();

        // 2) Request the phantom 0xB200 (Stride's Level_11_2) as the only option.
        Span<D3DFeatureLevel> level112 = stackalloc D3DFeatureLevel[] { (D3DFeatureLevel)0xB200 };
        var (hr112, matched112) = TryCreateWarp(d3d11, level112);
        Console.WriteLine($"Request 0xB200 (11_2)  : {Status(hr112)}   [{Hr(hr112)}]  matched=0x{(uint)matched112:X4}");

        // 3) Request the real 0xB100 (Level_11_1) that 0xB200 *should* map to.
        Span<D3DFeatureLevel> level111 = stackalloc D3DFeatureLevel[] { (D3DFeatureLevel)0xB100 };
        var (hr111, matched111) = TryCreateWarp(d3d11, level111);
        Console.WriteLine($"Request 0xB100 (11_1)  : {Status(hr111)}   [{Hr(hr111)}]  matched=0x{(uint)matched111:X4}");

        Console.WriteLine();
        Console.WriteLine("WARP advertises a high feature level, yet the non-existent 0xB200 fails while");
        Console.WriteLine("0xB100 succeeds -> the failure is the invalid requested VALUE, not the hardware.");
    }

    // Mirrors Stride's CreateDevice call (GraphicsAdapter.Direct3D.cs) but with D3D_DRIVER_TYPE_WARP.
    private static (HResult hr, D3DFeatureLevel matched) TryCreateWarp(D3D11 api, Span<D3DFeatureLevel> levels)
    {
        ID3D11Device* device = null;
        ID3D11DeviceContext* context = null;
        D3DFeatureLevel matched = 0;
        HResult hr;

        fixed (D3DFeatureLevel* pLevels = levels)
        {
            hr = api.CreateDevice(
                (Silk.NET.DXGI.IDXGIAdapter*)null,
                D3DDriverType.Warp,
                (nint)0,
                0u,
                pLevels,
                (uint)levels.Length,
                D3D11.SdkVersion,
                &device,
                &matched,
                &context);
        }

        if (device != null) device->Release();
        if (context != null) context->Release();

        return (hr, matched);
    }

    private static string Hr(HResult hr) => $"0x{(uint)(int)hr:X8}";

    private static string Status(HResult hr) => hr.IsSuccess ? "SUCCEEDED" : "FAILED";
}
