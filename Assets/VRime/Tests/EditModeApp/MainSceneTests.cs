using System;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRime.App.Output;
using VRime.App.View;
using VRime.Core;
using VRime.Core.Conversion;
using VRime.Core.Input;
using Object = UnityEngine.Object;

namespace VRime.App.Tests
{
    /// <summary>シーンに保存した uGUI の構成を、起動時と同じ検証にかける。シーンは保存せずに閉じる。</summary>
    public sealed class MainSceneTests
    {
        const string ScenePath = "Assets/VRime/Scenes/Main.unity";
        const float RectTolerance = 0.01f;

        Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [Test]
        public void シーンの構成が正しい()
        {
            KeyboardApp app = Single<KeyboardApp>();
            Assert.DoesNotThrow(app.ValidateScene);
        }

        [Test]
        public void ボードはキャンバス全体を占め_候補欄はボード内のパネルと同じ領域にある()
        {
            var canvas = (RectTransform)Single<KeyboardView>().transform;
            var board = canvas.Find("Board") as RectTransform;
            Assert.IsNotNull(board, "Board がキーボードのキャンバスの直下にありません。");

            GripPanelView panels = Single<GripPanelView>();
            CandidateAreaView candidates = Single<CandidateAreaView>();

            Rect boardRect = UiRects.RectIn(board, canvas);
            AssertRectEqual(new Rect(0f, 0f, canvas.rect.width, canvas.rect.height), boardRect, "Board はキャンバス全体を占める");

            Rect panelsRect = UiRects.RectIn((RectTransform)panels.transform, canvas);
            Rect candidatesRect = UiRects.RectIn((RectTransform)candidates.transform, canvas);
            AssertRectEqual(panelsRect, candidatesRect, "CandidateArea は GripPanels と同じ領域");
            Assert.GreaterOrEqual(candidatesRect.xMin, boardRect.xMin - RectTolerance);
            Assert.GreaterOrEqual(candidatesRect.yMin, boardRect.yMin - RectTolerance);
            Assert.LessOrEqual(candidatesRect.xMax, boardRect.xMax + RectTolerance);
            Assert.LessOrEqual(candidatesRect.yMax, boardRect.yMax + RectTolerance);
            Assert.Greater(candidates.transform.GetSiblingIndex(), board.GetSiblingIndex(), "CandidateArea は Board より手前に描画される");

            Assert.IsTrue(panels.gameObject.activeSelf, "シーンの既定では GripPanels が有効");
            Assert.IsFalse(candidates.gameObject.activeSelf, "シーンの既定では CandidateArea は非表示");
        }

        /// <summary>
        /// シーンのセルの仮の文字（文字・ヒント）とセルの有効・無効を、実行時に開いた直後の表示と照合する。
        /// 期待値は、既定の設定のセッションの表示を、シーンのパネルに実行時と同じ処理で描画して作る（シーンは保存しない）。
        /// 「貼付」は、主な利用状況である、使える状態（前面のウィンドウが VRChat）に合わせる。
        /// </summary>
        [Test]
        public void グリップのパネルのセルの仮の文字は開いた直後の表示と一致する()
        {
            GripPanelView panels = Single<GripPanelView>();
            Dictionary<string, string> sceneState = CellState(panels);

            var settings = new KeyboardSettings();
            var session = new KeyboardSession(settings, new NullEffects());
            session.SetPasteModeAvailable(true);
            KeyboardTheme theme = ScriptableObject.CreateInstance<KeyboardTheme>();
            try
            {
                panels.Initialize(settings.ConsonantHand, new ActiveTheme(theme));
                panels.Refresh(session.GripInput, true);
            }
            finally
            {
                Object.DestroyImmediate(theme);
            }

            Dictionary<string, string> runtimeState = CellState(panels);
            var differences = new List<string>();
            foreach (KeyValuePair<string, string> pair in runtimeState)
            {
                if (sceneState[pair.Key] != pair.Value)
                    differences.Add(pair.Key + ": シーン「" + sceneState[pair.Key] + "」・実行時「" + pair.Value + "」");
            }
            Assert.IsEmpty(differences, "シーンの仮の文字が実行時の表示と異なります。\n" + string.Join("\n", differences));
        }

        [Test]
        public void 変換中はパネルを隠して候補欄を表示し_入力へ戻るとパネルを再表示する()
        {
            KeyboardView keyboard = Single<KeyboardView>();
            GripPanelView panels = Single<GripPanelView>();
            CandidateAreaView candidates = Single<CandidateAreaView>();
            var waiting = candidates.transform.Find("Waiting").gameObject;
            var banner = candidates.transform.Find("Banner").gameObject;
            var viewport = candidates.transform.Find("Viewport").gameObject;
            var row = (RectTransform)viewport.transform.Find("Row");

            WithInitializedKeyboard(keyboard, (session, driver) =>
            {
                Assert.IsTrue(keyboard.RefreshIfChanged());
                Assert.AreEqual(KeyboardMode.Input, session.Mode);
                Assert.IsTrue(panels.gameObject.activeSelf);
                Assert.IsFalse(candidates.gameObject.activeSelf);

                int requestId = driver.StartConversion();
                Assert.IsTrue(keyboard.RefreshIfChanged());
                Assert.AreEqual(KeyboardMode.WaitingConversion, session.Mode);
                Assert.IsFalse(panels.gameObject.activeSelf);
                Assert.IsTrue(candidates.gameObject.activeSelf);
                Assert.IsTrue(waiting.activeSelf);
                Assert.IsFalse(viewport.activeSelf);
                Assert.IsFalse(banner.activeSelf);

                session.CompleteConversion(requestId, new[]
                {
                    new ConversionSegment("あ", new[] { "亜", "あ" }),
                });
                Assert.IsTrue(keyboard.RefreshIfChanged());
                Assert.AreEqual(KeyboardMode.Converting, session.Mode);
                Assert.IsFalse(panels.gameObject.activeSelf);
                Assert.IsTrue(candidates.gameObject.activeSelf);
                Assert.IsFalse(waiting.activeSelf);
                Assert.IsTrue(viewport.activeSelf);
                Assert.IsFalse(banner.activeSelf);
                Assert.AreEqual(0f, row.anchoredPosition.y, RectTolerance, "バナーがないときは文節の並びを上端に置く");

                driver.CancelConversion();
                Assert.IsTrue(keyboard.RefreshIfChanged());
                Assert.AreEqual(KeyboardMode.Input, session.Mode);
                Assert.IsTrue(panels.gameObject.activeSelf);
                Assert.IsFalse(candidates.gameObject.activeSelf);
            });
        }

        [Test]
        public void 変換に失敗したときはバナーを文節の並びの直上に表示する()
        {
            KeyboardView keyboard = Single<KeyboardView>();
            GripPanelView panels = Single<GripPanelView>();
            CandidateAreaView candidates = Single<CandidateAreaView>();
            var areaRect = (RectTransform)candidates.transform;
            var banner = (RectTransform)candidates.transform.Find("Banner");
            var viewport = candidates.transform.Find("Viewport").gameObject;
            var row = (RectTransform)viewport.transform.Find("Row");

            WithInitializedKeyboard(keyboard, (session, driver) =>
            {
                keyboard.RefreshIfChanged();
                int requestId = driver.StartConversion();
                session.FailConversion(requestId, "通信できません");

                Assert.IsTrue(keyboard.RefreshIfChanged());
                Assert.AreEqual(KeyboardMode.Converting, session.Mode);
                Assert.IsFalse(panels.gameObject.activeSelf);
                Assert.IsTrue(candidates.gameObject.activeSelf);
                Assert.IsTrue(banner.gameObject.activeSelf);
                Assert.IsTrue(viewport.activeSelf);

                Rect bannerRect = UiRects.RectIn(banner, areaRect);
                Rect rowRect = UiRects.RectIn(row, areaRect);
                Assert.Greater(bannerRect.width, 0f);
                Assert.AreEqual(0f, bannerRect.yMin, RectTolerance, "バナーは候補欄の上端に置く");
                Assert.AreEqual(bannerRect.xMin, rowRect.xMin, RectTolerance, "バナーと文節の並びは左端をそろえる");
                Assert.Greater(rowRect.yMin, bannerRect.yMax, "文節の並びはバナーの下へずらす");
            });
        }

        static void WithInitializedKeyboard(KeyboardView keyboard, Action<KeyboardSession, SessionDriver> body)
        {
            var settings = new KeyboardSettings();
            var driver = new SessionDriver(settings);
            var monitor = new ForegroundWindowMonitor(new EmptyWindowSource(), 0);
            KeyboardTheme theme = ScriptableObject.CreateInstance<KeyboardTheme>();
            try
            {
                keyboard.Initialize(driver.Session, monitor, settings.ConsonantHand, new ActiveTheme(theme));
                body(driver.Session, driver);
            }
            finally
            {
                Object.DestroyImmediate(theme);
            }
        }

        static void AssertRectEqual(Rect expected, Rect actual, string message)
        {
            Assert.AreEqual(expected.xMin, actual.xMin, RectTolerance, message + " (xMin)");
            Assert.AreEqual(expected.yMin, actual.yMin, RectTolerance, message + " (yMin)");
            Assert.AreEqual(expected.xMax, actual.xMax, RectTolerance, message + " (xMax)");
            Assert.AreEqual(expected.yMax, actual.yMax, RectTolerance, message + " (yMax)");
        }

        /// <summary>セルの有効・無効と、セルの下の文字（無効なセルの文字は表示されないため含めない）。キーは階層のパス。</summary>
        static Dictionary<string, string> CellState(GripPanelView panels)
        {
            var state = new Dictionary<string, string>();
            foreach (GripPanelCell cell in panels.GetComponentsInChildren<GripPanelCell>(true))
            {
                bool active = cell.gameObject.activeSelf;
                state.Add(SceneChecks.PathOf(cell.transform), active ? "有効" : "無効");
                if (!active) continue;
                foreach (TMP_Text text in cell.GetComponentsInChildren<TMP_Text>(true))
                    state.Add(SceneChecks.PathOf(text.transform), text.text);
            }
            return state;
        }

        T Single<T>() where T : Component
        {
            var found = new List<T>();
            foreach (GameObject root in _scene.GetRootGameObjects()) found.AddRange(root.GetComponentsInChildren<T>(true));
            Assert.AreEqual(1, found.Count, typeof(T).Name + " の数");
            return found[0];
        }

        sealed class SessionDriver
        {
            readonly KeyboardSettings _settings;
            readonly NullEffects _effects = new NullEffects();
            double _time;

            public SessionDriver(KeyboardSettings settings)
            {
                _settings = settings;
                Session = new KeyboardSession(settings, _effects);
                Open();
            }

            public KeyboardSession Session { get; }

            /// <summary>「あ」を入力して変換を要求し、要求 ID を返す。</summary>
            public int StartConversion()
            {
                // 子音側のセル 0（左上: あ行）と母音側の中央を選び、母音側のトリガーで「あ」を入力する。
                var topLeft = new StickValue(-0.7071f, 0.7071f);
                TickByRole(consonant: new HandState(topLeft, 0f, false, false));
                TickByRole(consonant: new HandState(topLeft, 0f, false, false), vowel: new HandState(StickValue.Zero, 1f, false, false));
                TickByRole(consonant: new HandState(topLeft, 0f, false, false));
                TickByRole();

                // 母音側のグリップを握ってセル 7（下中央: 変換）を選び、子音側のトリガーで実行する。
                var down = new StickValue(0f, -1f);
                var vowelConvert = new HandState(down, 0f, true, true);
                TickByRole(vowel: vowelConvert);
                TickByRole(consonant: new HandState(StickValue.Zero, 1f, false, false), vowel: vowelConvert);
                TickByRole(vowel: vowelConvert);
                TickByRole();
                Assert.Greater(_effects.LastConversionRequestId, 0, "変換の要求が発生していません。");
                return _effects.LastConversionRequestId;
            }

            public void CancelConversion()
            {
                TickByRole(consonant: new HandState(StickValue.Zero, 0f, false, true));
                TickByRole();
            }

            void Open()
            {
                var held = new HandState(StickValue.Zero, 0f, true, true);
                TickByRole(held, held);
                TickByRole();
                TickByRole(held, held);
                TickByRole();
                Assert.IsTrue(Session.IsOpen, "キーボードを開けませんでした。");
            }

            void TickByRole(HandState consonant = default, HandState vowel = default)
            {
                _time += 0.016;
                ControllerFrame frame = _settings.ConsonantHand == Hand.Left
                    ? new ControllerFrame(consonant, vowel)
                    : new ControllerFrame(vowel, consonant);
                Session.Tick(frame, _time);
            }
        }

        sealed class EmptyWindowSource : IForegroundWindowSource
        {
            public bool TryGetForeground(out IntPtr handle, out int processId)
            {
                handle = IntPtr.Zero;
                processId = 0;
                return false;
            }

            public ForegroundWindowInfo Describe(IntPtr handle, int processId) => null;
        }

        sealed class NullEffects : IKeyboardEffects
        {
            public int LastConversionRequestId { get; private set; }

            public void OnOpenChanged(bool isOpen) { }
            public void OnHaptic(Hand hand, HapticKind kind) { }
            public void OnConversionRequested(int requestId, string reading) { LastConversionRequestId = requestId; }
            public bool OnSendRequested(string text) { return true; }
            public bool OnEmptyCommitRequested() { return true; }
        }
    }
}
