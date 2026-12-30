using Tideway.Core;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Tideway
{
    public sealed partial class GameApp
    {
        private bool _practice = false;

#if UNITY_WEBGL && !UNITY_EDITOR
        private const string ExportAction = "CSV 내려받기";
        [DllImport("__Internal")] private static extern int TidewayPractice();
        [DllImport("__Internal")] private static extern int TidewaySaveCsv(string data, int practice);
        [DllImport("__Internal")] private static extern void TidewayScreen(string view, int port, int turn,
            int chips, int hint);

        private void ReportBrowserScreen()
        {
            // 페이지의 안내문에는 현재 보이는 정보만 전달한다. 저장 데이터와 미공개 눈은 보내지 않는다.
            int hint = 0;
            if (_practice && _run != null && !_run.Daily && _run.Turns.Count == 0)
            {
                if (_run.Phase == Phase.Bet)
                    hint = _band == Band.Beacon && _stakeIndex == 2 ? 1 : 2;
                else if (_run.Phase == Phase.Reveal && !_rolling && _run.Guess == Band.Beacon && _run.Stake == 20)
                    hint = 3;
            }
            if (_run != null && _run.Showdown)
            {
                if (_run.Phase == Phase.Fork) hint = 4;
                else if (AutoResult) hint = 5;
                else if (_run.Phase == Phase.Bet && !_picked) hint = 6;
                else if (_run.Phase == Phase.Reveal && _run.Correction != 0 && hint != 3) hint = 7;
            }
            TidewayScreen(View, (_run?.PortIndex ?? -1) + 1, _run?.Turns.Count ?? 0, _run?.Chips ?? 0, hint);
        }
#else
        private const string ExportAction = "CSV 저장 및 경로 복사";
        private void ReportBrowserScreen() { }
#endif
    }
}
