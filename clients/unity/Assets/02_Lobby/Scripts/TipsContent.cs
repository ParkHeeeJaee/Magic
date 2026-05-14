using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// '알아두면 좋은 팁'의 콘텐츠 목록을 관리하는 ScriptableObject입니다.
/// 이 파일을 통해 씬에 종속되지 않는 데이터 자산을 만들 수 있습니다.
/// </summary>
[CreateAssetMenu(fileName = "TipsContent", menuName = "Game/Tips Content", order = 1)]
public class TipsContent : ScriptableObject
{
    // TipData 클래스를 리스트 형태로 가지고 있어, 여러 개의 팁을 인스펙터에서 관리할 수 있습니다.
    public List<TipData> tips;
}

/// <summary>
/// 개별 팁 하나에 대한 데이터를 담는 클래스입니다.
/// [System.Serializable]을 통해 인스펙터 창에 표시하고 수정할 수 있습니다.
/// </summary>
[System.Serializable]
public class TipData
{
    [Tooltip("팁에 표시될 이미지 또는 GIF")]
    public Sprite tipImage;

    [Tooltip("팁의 제목")]
    public string tipTitle;

    // ✨ [추가] 소제목을 위한 필드입니다.
    [Tooltip("팁의 소제목")]
    public string tipSubtitle;

    [Tooltip("팁의 상세 설명 (여러 줄 입력 가능)")]
    [TextArea(3, 10)] // 인스펙터에서 여러 줄로 편하게 입력할 수 있도록 합니다.
    public string tipDescription;
}

