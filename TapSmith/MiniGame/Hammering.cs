using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class Hammering : MonoBehaviour
{
    [Header("Game Settings")]
    [SerializeField] private float limit_time = 20f; // 제한 시간 (초)

    [Header("UI 오브젝트")]
    [SerializeField] private RectTransform bar; // 바 전체 영역
    [SerializeField] private RectTransform arrow; // 움직이는 화살표(별)
    [SerializeField] private Transform strikeZoneParent; // 스트라이크 존이 생성될 부모 오브젝트
    [SerializeField] private GameObject hammerObject; // 망치 3D 오브젝트
    [SerializeField] private Animator hammerAnimator; // 망치 애니메이션 컨트롤러
    //[SerializeField] private Color successColor = Color.yellow;
    //[SerializeField] private Color failColor = Color.gray;

    [Header("게임 설정")]
    [SerializeField] private float baseArrowSpeed = 400f; // 기본 화살표 이동 속도
    [SerializeField] private float currentCompletion = 0f; // 완성도
    [SerializeField] private float arrowStopDuration = 0.5f; // 화살표 정지 시간
    [SerializeField] private float completionDecreasePerSecond = 1f; // 초당 감소하는 완성도 값

    [Header("스테이지 데이터")]
    [SerializeField] private bool[] stageStrikeZoneAvailability; // 스테이지별 스트라이크 존 등장 여부
    [SerializeField] private int[] successValues; // 각 스트라이크 존별 성공 시 완성도 증가량
    [SerializeField] private int[] failValues; // 각 스트라이크 존별 실패 시 완성도 감소량
    [SerializeField] private float[] speedMultipliers; // 각 스트라이크 존별 속도 배율
    [SerializeField] private float stageSpeedMultipliers; // 스테이지별 속도 배율
    //[SerializeField] private int currentStage = 0; // 현재 스테이지

    private bool isMovingRight = true;
    private bool isGameActive = false;
    private int currentStrikeZoneIndex = 0;
    private Image currentStrikeZoneImage;
    private bool isArrowStopped = false;
    private float arrowStopTimer = 0f;
    private float currentArrowSpeed; // 현재 적용된 화살표 속도
    private float remainingTime;
    private List<GameObject> strikeZonePrefabs = new List<GameObject>(); // 로드된 스트라이크 존 프리팹들
    private List<GameObject> activeStrikeZones = new List<GameObject>(); // 활성화된 스트라이크 존들
    private Dictionary<int, GameObject> strikeZonePool = new Dictionary<int, GameObject>(); // 스트라이크 존 풀

    public float GetCurrentCompletion() => currentCompletion;
    public float GetRemainingTime() => remainingTime;
    public float GetLimitTime() => limit_time;

    private void Start()
    {
        // 망치 애니메이션 컨트롤러가 없으면 자동으로 가져오기
        if (hammerAnimator == null && hammerObject != null)
        {
            hammerAnimator = hammerObject.GetComponent<Animator>();
        }
    }

    public void StartGame()
    {
        //Init();
        LoadStrikeZonePrefabs();
        InitializeGame();
    }

    public void Init(Table_StageInfo data)
    {
        // 기본값 초기화
        limit_time = 20f;
        baseArrowSpeed = (float)data.mg_3_timing_bar_base_speed;
        arrowStopDuration = 0.5f;
        //currentCompletion = 0f;
        //currentStage = 0;

        // 스테이지 데이터 초기화
        stageStrikeZoneAvailability = Array.ConvertAll(data.mg_3_strike_zone_enabled, x => x != 0);
        successValues = data.mg_3_progress_increase_on_strike_success;
        failValues = data.mg_3_progress_decrease_on_strike_fail;
        speedMultipliers = Array.ConvertAll(data.mg_3_timing_bar_speed_multiplier_per_strike, x => (float)x);
        stageSpeedMultipliers = (float)data.mg_3_timing_bar_speed_multiplier_per_stage;

        // // UI 색상 초기화
        // // successColor = Color.yellow;
        // // failColor = Color.gray;
    }

    private void LoadStrikeZonePrefabs()
    {
        // 스트라이크 존 프리팹들을 리소스에서 로드
        for (int i = 0; i < stageStrikeZoneAvailability.Length; i++)
        {
            string path = $"Prefabs/MiniGame3/StrikeZone{i + 1}"; // Resources/StrikeZones 폴더 내의 프리팹
            GameObject prefab = Resources.Load<GameObject>(path);
            if (prefab != null)
            {
                strikeZonePrefabs.Add(prefab);
                // 각 타입별로 하나의 인스턴스를 미리 생성하여 풀에 저장
                GameObject instance = Instantiate(prefab, strikeZoneParent);
                instance.SetActive(false);
                strikeZonePool[i] = instance;
            }
            else
            {
                Debug.LogError($"Failed to load strike zone prefab at path: {path}");
            }
        }
    }

    public void GameUpdate()
    {
        if (!isGameActive) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0)
        {
            EndGame();
            return;
        }

        // 초당 완성도 감소 (0 미만으로 떨어지지 않도록 보호)
        currentCompletion = Mathf.Max(0f, currentCompletion - (completionDecreasePerSecond * Time.deltaTime));

        if (isArrowStopped)
        {
            arrowStopTimer -= Time.deltaTime;
            if (arrowStopTimer <= 0)
            {
                isArrowStopped = false;
                ResetArrowPosition();
                GenerateStrikeZone();
            }
        }
        else
        {
            MoveArrow();
        }

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began && !isArrowStopped)
        {
            StopArrow();
            Judge();
        }
    }

    void InitializeGame()
    {
        remainingTime = limit_time;
        isGameActive = true;
        ResetArrowPosition();
        GenerateStrikeZone();
    }

    void ResetArrowPosition()
    {
        Vector2 pos = arrow.anchoredPosition;
        pos.x = -bar.rect.width / 2;
        arrow.anchoredPosition = pos;
        isMovingRight = true;
    }

    void StopArrow()
    {
        isArrowStopped = true;
        arrowStopTimer = arrowStopDuration;
        
        // 망치 내려치기 애니메이션 재생 (강제 재시작)
        if (hammerAnimator != null)
        {
            hammerAnimator.Rebind();
            hammerAnimator.Update(0f);
            hammerAnimator.Play("HammerAnim", 0, 0f);
        }
    }

    void MoveArrow()
    {
        Vector2 pos = arrow.anchoredPosition;
        float halfBar = bar.rect.width / 2;
        float move = currentArrowSpeed * Time.deltaTime * (isMovingRight ? 1 : -1);
        pos.x += move;

        if (pos.x > halfBar)
        {
            pos.x = halfBar;
            isMovingRight = false;
        }
        else if (pos.x < -halfBar)
        {
            pos.x = -halfBar;
            isMovingRight = true;
        }
        arrow.anchoredPosition = pos;
    }

    void UpdateArrowSpeed()
    {
        // 현재 스트라이크 존과 스테이지의 속도 배율 적용
        float strikeZoneMultiplier = speedMultipliers[currentStrikeZoneIndex];
        float stageMultiplier = stageSpeedMultipliers;
        currentArrowSpeed = baseArrowSpeed * strikeZoneMultiplier * stageMultiplier;
    }

    void Judge()
    {
        if (currentStrikeZoneImage == null) return;

        float arrowX = arrow.anchoredPosition.x;
        RectTransform strikeZoneRect = currentStrikeZoneImage.rectTransform;
        float zoneLeft = strikeZoneRect.anchoredPosition.x - strikeZoneRect.rect.width / 2;
        float zoneRight = strikeZoneRect.anchoredPosition.x + strikeZoneRect.rect.width / 2;

        if (arrowX >= zoneLeft && arrowX <= zoneRight)
        {
            // 성공 - 완성도가 100을 넘지 않도록 체크
            float newCompletion = currentCompletion + successValues[currentStrikeZoneIndex];
            currentCompletion = Mathf.Min(100f, newCompletion);
        }
        else
        {
            // 실패 - 완성도가 0보다 클 때만 감소
            if (currentCompletion > 0)
            {
                currentCompletion = Mathf.Max(0f, currentCompletion - failValues[currentStrikeZoneIndex]);
            }
        }
    }

    void GenerateStrikeZone()
    {
        // 이전 스트라이크 존 비활성화
        if (currentStrikeZoneImage != null)
        {
            currentStrikeZoneImage.gameObject.SetActive(false);
        }

        // 배열 길이 체크
        if (stageStrikeZoneAvailability == null || stageStrikeZoneAvailability.Length == 0)
        {
            Debug.LogError("stageStrikeZoneAvailability 배열이 초기화되지 않았습니다.");
            return;
        }

        // 사용 가능한 스트라이크 존 목록 생성
        List<int> availableZones = new List<int>();
        for (int i = 0; i < stageStrikeZoneAvailability.Length; i++)
        {
            if (stageStrikeZoneAvailability[i])
            {
                availableZones.Add(i);
            }
        }

        if (availableZones.Count > 0)
        {
            // 랜덤하게 스트라이크 존 선택
            currentStrikeZoneIndex = availableZones[UnityEngine.Random.Range(0, availableZones.Count)];

            // 풀에서 해당 타입의 스트라이크 존 가져오기
            if (strikeZonePool.TryGetValue(currentStrikeZoneIndex, out GameObject strikeZoneObj))
            {
                strikeZoneObj.SetActive(true);
                currentStrikeZoneImage = strikeZoneObj.GetComponent<Image>();

                // 스트라이크 존을 바의 중앙에 위치
                RectTransform rectTransform = strikeZoneObj.GetComponent<RectTransform>();
                rectTransform.anchoredPosition = Vector2.zero;

                // 색상 초기화
                currentStrikeZoneImage.color = Color.white;

                // 화살표 속도 업데이트
                UpdateArrowSpeed();
            }
            else
            {
                Debug.LogError($"스트라이크 존 풀에서 인덱스 {currentStrikeZoneIndex}의 오브젝트를 찾을 수 없습니다.");
            }
        }
    }

    private void EndGame()
    {
        isGameActive = false;
        Debug.Log($"게임 종료! 최종 완성도: {currentCompletion}");
    }

    private void OnDestroy()
    {
        // 게임 종료 시 생성된 모든 스트라이크 존 제거
        foreach (var strikeZone in strikeZonePool.Values)
        {
            if (strikeZone != null)
            {
                Destroy(strikeZone);
            }
        }
        strikeZonePool.Clear();
    }
}
