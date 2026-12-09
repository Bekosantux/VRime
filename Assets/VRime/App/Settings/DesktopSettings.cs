namespace VRime.App.Settings
{
    /// <summary>デスクトップのアプリへの出力に関わる設定（docs/spec/output.md「デスクトップのアプリ」）。</summary>
    public sealed class DesktopSettings
    {
        public static readonly DesktopSettings Default = new DesktopSettings(sendEnterOnEmptyCommit: true);

        public DesktopSettings(bool sendEnterOnEmptyCommit)
        {
            SendEnterOnEmptyCommit = sendEnterOnEmptyCommit;
        }

        /// <summary>送信先がデスクトップのアプリのとき、入力バッファが空の確定で Enter キーを送る。</summary>
        public bool SendEnterOnEmptyCommit { get; }

        public DesktopSettings WithSendEnterOnEmptyCommit(bool value) => new DesktopSettings(value);

        public bool Equals(DesktopSettings other) => other != null && SendEnterOnEmptyCommit == other.SendEnterOnEmptyCommit;

        public override bool Equals(object obj) => Equals(obj as DesktopSettings);

        public override int GetHashCode() => SendEnterOnEmptyCommit ? 1 : 0;
    }
}
