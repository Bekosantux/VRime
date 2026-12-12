using System;
using UnityEngine;
using VRime.App.Input;
using VRime.App.Settings;

namespace VRime.App.Platform
{
    /// <summary>
    /// VR 機器なしで開発するための環境。PC のキーボードで入力し、振動は表示用に保持するだけ。
    /// 表示は Game ビューのプレビュー（<see cref="View.KeyboardPreview"/>）が担うため、開閉と位置に伴う処理はない。
    /// Tab キーで、ダッシュボードの設定タブを開いた状態（ダッシュボードの表示を含む）を模す。
    /// </summary>
    public sealed class DebugKeyboardPlatform : IKeyboardPlatform
    {
        public const KeyCode SettingsToggleKey = KeyCode.Tab;

        readonly DebugKeyboardControllerSource _controller = new DebugKeyboardControllerSource();
        readonly DebugHapticOutput _haptics = new DebugHapticOutput();

        public IControllerSource Controller => _controller;
        public IHapticOutput Haptics => _haptics;

        /// <summary>プレビューの表示用。</summary>
        public DebugHapticOutput DebugHaptics => _haptics;

        /// <summary>設定タブはダッシュボードの中にあるため、ダッシュボードが入力を持っているとみなす。</summary>
        public bool IsDashboardHoldingInput => IsSettingsVisible;

        public bool IsSettingsVisible { get; private set; }

        /// <summary>PC のキーボードの入力は、前面のウィンドウにしか届かない。</summary>
        public bool RequiresOwnWindowFocus => true;

        /// <summary>SteamVR に接続しないため、自動で起動するかどうかを扱えない。</summary>
        public bool? AutoLaunch => null;

        public void SetAutoLaunch(bool enabled)
        {
            throw new NotSupportedException("開発用の環境では、SteamVR の自動起動を変えられません。");
        }

        public event Action QuitRequested
        {
            add { }
            remove { }
        }

        public void BeginFrame()
        {
            if (UnityEngine.Input.GetKeyDown(SettingsToggleKey)) IsSettingsVisible = !IsSettingsVisible;
        }

        public void OnOpenChanged(bool isOpen)
        {
        }

        public void SetPlacementPreviewVisible(bool visible)
        {
        }

        public void SetPlacement(KeyboardPlacement placement)
        {
            if (placement == null) throw new ArgumentNullException(nameof(placement));
        }

        public void SetBoardOpacity(float opacity)
        {
            if (!(opacity >= 0f && opacity <= 1f))
                throw new ArgumentOutOfRangeException(nameof(opacity), opacity, "0〜1 である必要があります。");
        }

        public void Dispose()
        {
        }
    }
}
