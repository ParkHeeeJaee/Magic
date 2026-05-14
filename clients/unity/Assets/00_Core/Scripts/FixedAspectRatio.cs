using UnityEngine;

public class FixedAspectRatio : MonoBehaviour
{
    public float targetAspectRatio = 16f / 9f; // 1920x1080은 16:9 비율입니다.
    public Camera gameCamera; // 이 스크립트가 적용될 카메라

    void Awake()
    {
        if (gameCamera == null)
        {
            gameCamera = GetComponent<Camera>();
        }
        if (gameCamera == null)
        {
            Debug.LogError("FixedAspectRatio: No Camera found on this GameObject or assigned.");
            return;
        }

        SetFixedAspectRatio();
    }

    // 해상도 변경 시마다 호출하여 비율을 재조정
    void Update() // 또는 LateUpdate()
    {
        SetFixedAspectRatio();
    }

    void SetFixedAspectRatio()
    {
        // 현재 화면의 가로 세로 비율
        float currentAspectRatio = (float)Screen.width / Screen.height;

        // 목표 비율과 현재 비율 비교
        if (currentAspectRatio > targetAspectRatio)
        {
            // 현재 화면이 목표보다 가로가 더 넓다 (필러박스)
            float widthRatio = targetAspectRatio / currentAspectRatio;
            gameCamera.rect = new Rect((1f - widthRatio) / 2f, 0f, widthRatio, 1f);
        }
        else if (currentAspectRatio < targetAspectRatio)
        {
            // 현재 화면이 목표보다 세로가 더 길다 (레터박스)
            float heightRatio = currentAspectRatio / targetAspectRatio;
            gameCamera.rect = new Rect(0f, (1f - heightRatio) / 2f, 1f, heightRatio);
        }
        else
        {
            // 비율이 정확히 일치
            gameCamera.rect = new Rect(0f, 0f, 1f, 1f);
        }
    }
}