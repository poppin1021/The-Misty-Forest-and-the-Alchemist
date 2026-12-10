using UnityEngine;

// 실행 중 배치를 다시 만들지 않는다. Canvas의 객체와 테마를 찾아 편집하기 위한 표식이다.
public class FieldKitCanvas:MonoBehaviour
{
 public FieldKitTheme theme;
 [TextArea(2,5)]public string editingGuide="B안 야전 연금 도구. 위치/크기는 Canvas의 RectTransform에서 수정합니다. 가죽 바닥·종이 조합 안내·나무 버튼을 구분합니다.";
 public GameObject reservedSkills;
}
