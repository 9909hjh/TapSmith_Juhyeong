using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

public class SmeltingFurnace : MonoBehaviour
{
    [Header("Game Settings")]
    [SerializeField] private float limit_time = 60f; // 제한 시간 (초)
    [SerializeField] private float temperature_decay = 10f; // 초당 온도 감소량
    [SerializeField] private float temperature_rise = 50f; // 터치 시 온도 증가량
    [SerializeField] private float completionIncreaseRate = 5f; // 초당 완성도 증가량

    [Header("Animation Settings")]
    [SerializeField] private Animator furnaceAnimator; // 용광로 애니메이션 컨트롤러
    [SerializeField] private float normalAnimationSpeed = 1f; // 기본 애니메이션 속도
    [SerializeField] private float touchAnimationSpeed = 10f; // 터치 시 애니메이션 속도
    [SerializeField] private float animationSpeedDuration = 0.5f; // 애니메이션 속도 지속 시간
    [SerializeField] private string animationStateName = "Scene"; // 애니메이션 상태 이름

    [Header("Temperature Settings")]
    [SerializeField] public float temperature_min = 0f;
    [SerializeField] public float temperature_max = 2000f;
    [SerializeField] public float optimalTemperature = 1500f;
    [SerializeField] public float temperatureTolerance = 200f; // 적정 온도 영역 범위

    // 현재 상태
    private float currentTemperature = 0f;
    private float currentCompletion = 0f;
    private float remainingTime;
    private bool isGameActive = false;
    private float animationSpeedTimer = 0f; // 애니메이션 속도 타이머

    // 이벤트
    public UnityEvent<float> onTemperatureChanged;
    public UnityEvent<float> onCompletionChanged;
    public UnityEvent<float> onTimeChanged;
    public UnityEvent onGameEnd;

    private void Start()
    {
        // 애니메이션 컨트롤러 초기화
        if (furnaceAnimator == null)
        {
            furnaceAnimator = GetComponent<Animator>();
        }
        
        if (furnaceAnimator != null)
        {
            furnaceAnimator.speed = normalAnimationSpeed;
            // 애니메이션 상태 초기화
            furnaceAnimator.Play(animationStateName, 0, 0f);
        }
        
        StartGame();
    }

    public void Init(Table_StageInfo data)
    {
        // GameMgr에서 변수들을 가져와 초기화
        if (data != null)
        {
            temperature_decay = (float)data.mg_1_temp_decrease_on_no_touch;
            temperature_rise = (float)data.mg_1_temp_increase_on_touch;
            completionIncreaseRate = (float)data.mg_1_progress_increase_on_proper_temp;
            temperatureTolerance = (float)data.mg_1_temp_tolerance;
        }
        else
        {
            Debug.LogWarning("GameMgr.Instance is null. Using default values.");
        }
    }

    public void StartGame()
    {
        currentTemperature = temperature_min;
        currentCompletion = 0f;
        remainingTime = limit_time;
        isGameActive = true;
    }

    // private void Update()
    // {
    //     if (!isGameActive) return;

    //     // 시간 감소
    //     remainingTime -= Time.deltaTime;
    //     onTimeChanged?.Invoke(remainingTime);

    //     // 온도 감소
    //     currentTemperature = Mathf.Max(temperature_min, currentTemperature - temperature_decay * Time.deltaTime);
    //     onTemperatureChanged?.Invoke(currentTemperature);

    //     // 적정 온도 영역 체크 및 완성도 증가
    //     if (IsInOptimalTemperature())
    //     {
    //         currentCompletion = Mathf.Min(100f, currentCompletion + completionIncreaseRate * Time.deltaTime);
    //         onCompletionChanged?.Invoke(currentCompletion);
    //     }

    //     // 게임 종료 조건 체크
    //     // Temp : 성공 . 실패 여부 변수 만들어서 구분하기
    //     if (remainingTime <= 0f || currentCompletion >= 100f)
    //     {
    //         EndGame();
    //     }
    // }

    public void GameUpdate()
    {
        // 온도 감소
        currentTemperature = Mathf.Max(temperature_min, currentTemperature - temperature_decay * Time.deltaTime);
        onTemperatureChanged?.Invoke(currentTemperature);

        // 애니메이션 속도 타이머 업데이트
        if (furnaceAnimator != null)
        {
            if (animationSpeedTimer > 0)
            {
                animationSpeedTimer -= Time.deltaTime;
                if (animationSpeedTimer <= 0)
                {
                    furnaceAnimator.speed = normalAnimationSpeed;
                }
            }
            
            // 애니메이션이 멈춰있으면 다시 재생
            if (!furnaceAnimator.GetCurrentAnimatorStateInfo(0).loop && 
                furnaceAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1.0f)
            {
                furnaceAnimator.Play(animationStateName, 0, 0f);
            }
        }

        // 적정 온도 영역 체크 및 완성도 증가
        if (IsInOptimalTemperature())
        {
            currentCompletion = Mathf.Min(100f, currentCompletion + completionIncreaseRate * Time.deltaTime);
            onCompletionChanged?.Invoke(currentCompletion);
        }

        // 게임 종료 조건 체크
        // Temp : 성공 . 실패 여부 변수 만들어서 구분하기
        if (remainingTime <= 0f || currentCompletion >= 100f)
        {
            EndGame();
        }
    }

    public void OnTouch()
    {
        if (!isGameActive) return;

        currentTemperature = Mathf.Min(temperature_max, currentTemperature + temperature_rise);
        onTemperatureChanged?.Invoke(currentTemperature);

        // 애니메이션 속도 증가
        if (furnaceAnimator != null)
        {
            furnaceAnimator.speed = touchAnimationSpeed;
            animationSpeedTimer = animationSpeedDuration;
            // 애니메이션 재생 보장
            furnaceAnimator.Play(animationStateName, 0, furnaceAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime);
        }
    }

    private bool IsInOptimalTemperature()
    {
        return Mathf.Abs(currentTemperature - optimalTemperature) <= temperatureTolerance;
    }

    private void EndGame()
    {
        isGameActive = false;
        onGameEnd?.Invoke();
    }

    // Getter 메서드들
    public float GetCurrentTemperature() => currentTemperature;
    public float GetCurrentCompletion() => currentCompletion;
    public float GetRemainingTime() => remainingTime;
    public float GetLimitTime() => limit_time;

}
