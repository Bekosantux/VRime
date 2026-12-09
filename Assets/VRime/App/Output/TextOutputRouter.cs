using System;

namespace VRime.App.Output
{
    /// <summary>
    /// 送信先（<see cref="OutputTarget"/>）に応じて送り、入力バッファが空のときの確定を振り分ける（docs/spec/output.md「送信先」）。
    /// VRChat のチャットボックスなら OSC、それ以外（貼り付けモードの VRChat を含む）なら貼り付けで送る。前面が本アプリ自身のときは送らない。
    /// 失敗の通知に送信内容は含めない。
    /// </summary>
    public sealed class TextOutputRouter
    {
        readonly IChatboxOutput _chatbox;
        readonly IDesktopOutput _desktop;
        readonly Func<OutputTarget> _target;
        readonly Func<bool> _sendEnterOnEmptyCommit;

        /// <param name="sendEnterOnEmptyCommit">
        /// デスクトップのアプリで入力が空の確定に Enter を送るか。設定の変更をすぐに反映するため、呼ぶたびに読む。
        /// </param>
        public TextOutputRouter(IChatboxOutput chatbox, IDesktopOutput desktop, Func<OutputTarget> target, Func<bool> sendEnterOnEmptyCommit)
        {
            _chatbox = chatbox ?? throw new ArgumentNullException(nameof(chatbox));
            _desktop = desktop ?? throw new ArgumentNullException(nameof(desktop));
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _sendEnterOnEmptyCommit = sendEnterOnEmptyCommit ?? throw new ArgumentNullException(nameof(sendEnterOnEmptyCommit));
        }

        /// <summary>前面のウィンドウの監視に従うルーター。</summary>
        public static TextOutputRouter Create(VRChatChatbox chatbox, DesktopTextSender desktop, ForegroundWindowMonitor monitor,
            Func<bool> sendEnterOnEmptyCommit)
        {
            if (monitor == null) throw new ArgumentNullException(nameof(monitor));
            return new TextOutputRouter(chatbox, desktop, () => monitor.Target, sendEnterOnEmptyCommit);
        }

        public OutputResult Send(string text)
        {
            if (string.IsNullOrEmpty(text)) throw new ArgumentException("送信する文字列が空です。", nameof(text));

            OutputTarget target = CurrentTarget();
            switch (target.Kind)
            {
                case OutputTargetKind.None:
                    return OutputResult.Failed(OutputFailure.NoWindow, "送信先のウィンドウがありません");
                case OutputTargetKind.OwnWindow:
                    return OutputResult.Failed(OutputFailure.OwnWindow, "キーボード自身には送信できません");
                case OutputTargetKind.VRChat:
                    _chatbox.Send(text);
                    return OutputResult.Succeeded;
                case OutputTargetKind.VRChatPaste:
                case OutputTargetKind.Desktop:
                    return ToOutputResult(_desktop.Send(target.Window, text));
                default:
                    throw new InvalidOperationException("未知の送信先: " + target.Kind);
            }
        }

        /// <summary>
        /// 入力バッファが空のときの確定を、送信先に応じて実行する（docs/spec/output.md「入力バッファ」）。
        /// VRChat のチャットボックスなら表示を消し、設定がオンのデスクトップのアプリなら Enter を送る。
        /// 実行したときは true を返し、その結果を result に入れる。送信先が対象外のときは何もせずに false を返す。
        /// </summary>
        public bool TryCommitEmpty(out OutputResult result)
        {
            OutputTarget target = CurrentTarget();
            switch (target.Kind)
            {
                case OutputTargetKind.VRChat:
                    _chatbox.Clear();
                    result = OutputResult.Succeeded;
                    return true;
                case OutputTargetKind.Desktop:
                    if (!_sendEnterOnEmptyCommit()) break;
                    result = ToOutputResult(_desktop.SendEnter(target.Window));
                    return true;
                case OutputTargetKind.None:
                case OutputTargetKind.OwnWindow:
                case OutputTargetKind.VRChatPaste:
                    break;
                default:
                    throw new InvalidOperationException("未知の送信先: " + target.Kind);
            }
            result = default;
            return false;
        }

        OutputTarget CurrentTarget() => _target() ?? throw new InvalidOperationException("送信先が null です。");

        static OutputResult ToOutputResult(DesktopSendResult result)
        {
            switch (result)
            {
                case DesktopSendResult.Sent:
                    return OutputResult.Succeeded;
                case DesktopSendResult.TargetElevated:
                    return OutputResult.Failed(OutputFailure.ElevatedWindow, "管理者権限のウィンドウには送信できません");
                case DesktopSendResult.ClipboardBusy:
                    return OutputResult.Failed(OutputFailure.ClipboardBusy, "クリップボードが使用中のため送信できません");
                case DesktopSendResult.Failed:
                    return OutputResult.Failed(OutputFailure.SendFailed, "送信に失敗しました");
                default:
                    throw new InvalidOperationException("未知の送信結果");
            }
        }
    }
}
