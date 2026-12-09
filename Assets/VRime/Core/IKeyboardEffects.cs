using VRime.Core.Input;

namespace VRime.Core
{
    /// <summary>Core から App への通知。Core の状態遷移の中で同期的に呼ばれる。</summary>
    public interface IKeyboardEffects
    {
        /// <summary>
        /// 開閉が変わった。App は入力の優先度とオーバーレイの表示を切り替える。
        /// ダッシュボードによる一時停止・再開でも呼ばれる。
        /// </summary>
        void OnOpenChanged(bool isOpen);

        void OnHaptic(Hand hand, HapticKind kind);

        /// <summary>変換の要求。結果は同じ requestId で CompleteConversion / FailConversion に返す。</summary>
        void OnConversionRequested(int requestId, string reading);

        /// <summary>
        /// 入力バッファの内容の送信の要求。送信を同期的に試み、成否を返す。
        /// true のときだけ Core は入力バッファを空にする。false のときは内容を残し、振動で失敗を知らせる。
        /// 失敗の理由の表示は App が行う（Core が受け取るのは成否だけで、理由は受け取らない）。
        /// </summary>
        bool OnSendRequested(string text);

        /// <summary>
        /// 入力バッファが空のときの確定キーの要求（docs/spec/output.md「入力バッファ」）。送信先に応じた動作を同期的に試み、成否を返す。
        /// true のとき Core はそれまでの通知を消す。false のときは振動で知らせる。
        /// 動作を試みて失敗したときの理由の表示は App が行う。送信先が動作の対象外のときは、App は通知を出さずに false を返す。
        /// </summary>
        bool OnEmptyCommitRequested();
    }
}
