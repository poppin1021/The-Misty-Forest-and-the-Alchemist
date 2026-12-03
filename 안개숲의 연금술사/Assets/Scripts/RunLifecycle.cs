// 사망한 탐험은 이어할 수 없다. 현재 슬롯만 비우며 다른 슬롯은 유지한다.
public static class RunLifecycle
{
    public static bool HasEnded(GameSaveData data) => data != null && (data.runEnded || data.playerHP <= 0);
    public static bool End(int slot, GameSaveData data, out string message)
    {
        if (data != null) { data.runEnded = true; data.playerHP = 0; }
        if (slot < 1 || slot > 3 || SaveSystem.Delete(slot)) { message = "이번 탐험이 끝났습니다."; return true; }
        // 파일 삭제가 제한된 경우에도 사망 표시를 남겨 이전 전투로 돌아가지 않게 한다.
        var ended = new GameSaveData { runEnded = true, playerHP = 0, hasBattleState = false };
        if (SaveSystem.Save(slot, ended)) { message = "이번 탐험이 끝났습니다."; return true; }
        message = "탐험 종료 정보를 저장하지 못했습니다. 타이틀로 돌아가기를 다시 눌러주세요.";
        return false;
    }
}
