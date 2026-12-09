using System;
using VRime.App.Settings;

namespace VRime.App.SteamVR
{
    /// <summary>
    /// キーボードのオーバーレイの、HMD に対する相対位置（頭部固定。docs/spec/keyboard.md「表示位置」）。値は <see cref="KeyboardPlacement"/>（設定画面で変更できる）。
    /// 位置はキーボード本体（ボード）の中心の位置として指定する。キーボードのキャンバスはボードと同じ大きさのため、
    /// ボードの中心は OpenVR が基準にするテクスチャの中心と一致する。
    /// </summary>
    public static class OverlayPlacement
    {
        /// <summary>
        /// オーバーレイの座標系から HMD の座標系への変換（3x4 の行優先。<c>HmdMatrix34_t</c> の m0〜m11 の並び）。
        /// HMD の座標系は右手系で、+X が右、+Y が上、-Z が前。
        /// </summary>
        public static float[] ComputeOverlayToHmd(KeyboardPlacement placement)
        {
            if (placement == null) throw new ArgumentNullException(nameof(placement));

            // 傾きは X 軸まわりの回転。負の角度で、法線（オーバーレイの +Z）が上向きになり、下前方のボードが目の方を向く。
            float pitch = -placement.TiltDegrees * (float)Math.PI / 180f;
            float cos = (float)Math.Cos(pitch);
            float sin = (float)Math.Sin(pitch);

            // テクスチャの中心（ボードの中心）を (右, -下, -前) に置く。
            return new[]
            {
                1f, 0f, 0f, placement.RightMeters,
                0f, cos, -sin, -placement.DownMeters,
                0f, sin, cos, -placement.ForwardMeters,
            };
        }

        /// <summary>変換 <paramref name="matrix"/>（<see cref="ComputeOverlayToHmd"/> の形式）で点を変換する。</summary>
        public static (float x, float y, float z) Transform(float[] matrix, float x, float y, float z)
        {
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            if (matrix.Length != 12) throw new ArgumentException("3x4 の行列ではありません。", nameof(matrix));
            return (
                matrix[0] * x + matrix[1] * y + matrix[2] * z + matrix[3],
                matrix[4] * x + matrix[5] * y + matrix[6] * z + matrix[7],
                matrix[8] * x + matrix[9] * y + matrix[10] * z + matrix[11]);
        }
    }
}
