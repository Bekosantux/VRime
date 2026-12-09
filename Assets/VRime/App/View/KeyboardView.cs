using System;
using UnityEngine;
using VRime.App.Output;
using VRime.Core;
using VRime.Core.Input;

namespace VRime.App.View
{
    /// <summary>
    /// <see cref="KeyboardSession"/> の状態と送信先を uGUI に反映する。表示の内容はこれらの状態だけで決まり、入力の判断は持たない。
    /// 毎フレーム <see cref="RefreshIfChanged"/> を呼ぶと、<see cref="KeyboardSession.ViewVersion"/>・
    /// <see cref="ForegroundWindowMonitor.Version"/>・<see cref="ActiveTheme.Version"/> のどれかが変わったときだけ uGUI を更新する。
    /// テーマが変わったときは、状態によらない色（<see cref="ThemeColor"/>）も再設定する。
    /// キーボードのキャンバスに置く。部品の配置はシーンで決める。候補欄（<see cref="_candidates"/>）はグリップのパネル（<see cref="_panels"/>）と同じ領域に置き、
    /// 入力中はパネルを、変換の応答待ち・変換中は候補欄を表示する（docs/spec/conversion.md「候補欄」）。
    /// </summary>
    public sealed class KeyboardView : MonoBehaviour
    {
        [SerializeField] InputAreaView _input;
        [SerializeField] GripPanelView _panels;
        [SerializeField] CandidateAreaView _candidates;

        KeyboardSession _session;
        ForegroundWindowMonitor _monitor;
        ActiveTheme _theme;
        int _renderedVersion = -1;
        int _renderedTargetVersion = -1;
        int _renderedThemeVersion = -1;

        public void Validate()
        {
            SceneChecks.Require(_input, this, nameof(_input));
            SceneChecks.Require(_panels, this, nameof(_panels));
            SceneChecks.Require(_candidates, this, nameof(_candidates));
            SceneChecks.RequireUnder(_input, this, this, nameof(_input));
            SceneChecks.RequireUnder(_panels, this, this, nameof(_panels));
            SceneChecks.RequireUnder(_candidates, this, this, nameof(_candidates));
            _input.Validate();
            _panels.Validate();
            _candidates.Validate();
        }

        public void Initialize(KeyboardSession session, ForegroundWindowMonitor monitor, Hand consonantHand, ActiveTheme theme)
        {
            Validate();
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));
            _theme = theme ?? throw new ArgumentNullException(nameof(theme));
            _input.Initialize(theme);
            _panels.Initialize(consonantHand, theme);
            _candidates.Initialize(theme);
            _renderedVersion = -1;
            _renderedTargetVersion = -1;
            _renderedThemeVersion = -1;
        }

        /// <summary>表示に関わる状態が変わっていれば uGUI を更新して true を返す。</summary>
        public bool RefreshIfChanged()
        {
            int version = _session.ViewVersion;
            int targetVersion = _monitor.Version;
            int themeVersion = _theme.Version;
            if (version == _renderedVersion && targetVersion == _renderedTargetVersion && themeVersion == _renderedThemeVersion) return false;
            _renderedVersion = version;
            _renderedTargetVersion = targetVersion;
            if (themeVersion != _renderedThemeVersion)
            {
                _renderedThemeVersion = themeVersion;
                ThemeColor.ApplyAll(transform, _theme.Current);
            }

            _candidates.Refresh(_session);
            _input.Refresh(_session, _monitor.Target);
            _panels.Refresh(_session.GripInput, _session.Mode == KeyboardMode.Input);
            return true;
        }
    }
}
