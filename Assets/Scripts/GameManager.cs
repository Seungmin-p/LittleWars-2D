using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;

[Serializable]
public class UnitGroup
{
    public string className;      //클래스 이름
    public GameObject baseUnit;   //기본 유닛
    public GameObject upgradeUnit; //업그레이드 유닛
    public int upgradeState;       //업그레이드 확인용
}

//UI 전달용 유닛 정보 구조
public class UnitUIData
{
    //UnitUIData 객체를 생성하기 전 까지는 그냥 빈 공간
    public Sprite icon; 
    public int cost;
    public float speed;
    public float hp;
    public float atk;
}

public class GameManager : MonoBehaviour
{
    //게임 매니저 싱글톤 처리
    public static GameManager Instance { get; private set; }
    
    private void Awake()
    {
        //씬에 다른 게임 매니저가 없는지 체크
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        
        Time.timeScale = 0;
        costTimer = costTime;
        Cost = 0;

        UIManager.OnGameStartEvent += GameStart;
    }
    
    [SerializeField] UnitGroup[] units; //유닛 목록
    [SerializeField] float maxBaseHp = 30f; //기지 최대 체력
    [SerializeField] float costTime = 1f;
    
    //기지 상태별로 사용할 이미지, 파티클
    [SerializeField] Sprite[] blueBaseImage;
    [SerializeField] ParticleSystem blueBaseParticle;
    [SerializeField] Sprite[] redBaseImage;
    [SerializeField] ParticleSystem redBaseParticle;
    
    //각 기지 별 스프라이트 렌더러
    [SerializeField] SpriteRenderer blueBaseRenderer;
    [SerializeField] SpriteRenderer redBaseRenderer;
    
    //재시작 버튼
    [SerializeField] Button resetBtn;

    //오디오 매니저
    [SerializeField] AudioSource audioSource;
    
    //게임 난이도
    private Difficulty currentDifficulty;
    
    //각 기지별 체력 프로퍼티
    public float BlueBaseHp { get; private set; }
    public float RedBaseHp { get; private set; }
    
    private UnitGroup target;
    private float costTimer;
    public int Cost { get; private set; }
    
    //기지 피격 중첩 방지용 변수
    private bool isBlueHit = false;
    private bool isRedHit = false;
    
    
    public static event Action<int> OnCostChangedEvent; //코스트 변경 시 알림을 전달할 이벤트
    public static event Action OnUnitSummonedEvent;     //유닛 소환 성공 시 이벤트
    public static event Action<int> OnUnitUpgradedEvent; //업그레이드 진행 시 UI 수정용 이벤트
    public static event Action<bool, float, float> OnBaseHpChangedEvent; //기지 체력 변경 이벤트 (bool isBlue, float currentHp, float maxHp)
    public static event Action<bool> OnGameOverEvent; //게임이 끝났을 때 결과를 전달하는 이벤트

    private void Start()
    {
        //기지 체력 초기화 및 이벤트 호출
        BlueBaseHp = maxBaseHp;
        RedBaseHp = maxBaseHp;
        OnBaseHpChangedEvent?.Invoke(true, BlueBaseHp, maxBaseHp);
        OnBaseHpChangedEvent?.Invoke(false, RedBaseHp, maxBaseHp);
        
        //코스트 UI 세팅용 이벤트 호출
        OnCostChangedEvent?.Invoke(Cost);
        
        if (resetBtn != null)
            resetBtn.onClick.AddListener(RestartGame);
    }

    private void OnDestroy()
    {
        UIManager.OnGameStartEvent -= GameStart;
    }

    //실제 게임 시작
    private void GameStart(Difficulty diff)
    {
        Time.timeScale = 1;
        currentDifficulty = diff; //난이도 저장
        audioSource.Play(); //메인 브금 재생
    }

    private void Update()
    {
        CostUpdate();
    }

    private void CostUpdate()
    {
        if( Cost == 10 ) return;
        
        if (costTimer > 0)
        {
            costTimer -= Time.deltaTime;
        }
        else
        {
            if (Cost < 10)
            {
                Cost++;
                costTimer = costTime;
                OnCostChangedEvent?.Invoke(Cost);
            }
        }
    }
    
    //버튼을 눌러서 호출할 유닛 스폰 메소드
    public void OnClickSummonUnit(int unitIndex)
    {
        //만약 마법사를 소환하려 했다면 무시하기
        if( unitIndex == 0 ) return;
        
        //소환 대상 정보 가져오기
        target = units[unitIndex];
        
        //소환할 대상의 업그레이드 상태를 보고, 업그레이드 유닛과 기본 유닛중에 선택
        GameObject prefabToSpawn = target.upgradeState > 0 ? target.upgradeUnit : target.baseUnit;
        
        //소환 대상에 문제가 없다면
        if (prefabToSpawn != null)
        {
            //소환 대상의 스크립트를 가져와서 프로퍼티 코스트 값 확인
            Unit unitScript = prefabToSpawn.GetComponent<Unit>();
            int spawnCost = unitScript.Cost;
            
            //현재 스폰시킬 수 있는 코스트가 충분하다면
            if (Cost >= spawnCost)
            {
                //코스트 차감 및 이벤트 호출
                Cost -= spawnCost;
                OnCostChangedEvent?.Invoke(Cost);
                OnUnitSummonedEvent?.Invoke();
                
                //유닛 소환
                Instantiate(prefabToSpawn);
            }
            else
            {
                Debug.Log("코스트 부족");
            }
        }
    }

    //버튼을 눌러서 호출할 유닛 업그레이드 메소드
    public void OnClickUpgradeUnit(int unitIndex)
    {
        //업그레이드 비용은 10 코스트
        if (Cost < 10) return;
        
        //대상 유닛 정보 가져오기
        target = units[unitIndex];
        
        //대상 유닛의 최고 단계 파악 및 이미 최고단계인 경우 무시
        int maxState = (unitIndex == 0) ? 2 : 1;
        if (target.upgradeState >= maxState) return;
        
        //코스트 지출 및 이벤트 호출
        Cost -= 10;
        OnCostChangedEvent?.Invoke(Cost);

        //업그레이드 진행
        target.upgradeState++;
        
        //마법사인 경우 마법사 스폰 로직 별도 실행
        if (unitIndex == 0)
        {
            SpawnWizard();
        }
        
        //업그레이드 이벤트 호출
        OnUnitUpgradedEvent?.Invoke(unitIndex);
    }

    //마법사 스폰용 메소드
    private void SpawnWizard()
    {
        //사실 스폰이 아니라 활성화 / 비활성화
        if (target.upgradeState == 1)
        {
            target.baseUnit.SetActive(true);
        } 
        else if (target.upgradeState == 2)
        {
            target.baseUnit.SetActive(false);
            target.upgradeUnit.SetActive(true);
        }
    }
    
    //UI 매니저의 업그레이드 버튼 출력용 메소드
    //값 변경이 아니라 순수하게 가능한 여부를 반환하기 때문에 public으로 써도 무방함
    public bool CanUpgrade(int unitIndex)
    {
        //마법사는 2단계까지, 나머지는 1단계까지만 업그레이드 가능
        int maxState = (unitIndex == 0) ? 2 : 1;
        
        //코스트가 10 이상이고, 아직 최고 레벨에 도달하지 않았다면 true 반환
        return (Cost >= 10) && (units[unitIndex].upgradeState < maxState);
    }
    
    //UI 매니저의 유닛 데이터 업데이트를 위한 메소드
    //마찬가지로 값을 가져가기만 해서 public 사용
    public UnitUIData GetUnitInfo(int unitIndex)
    {
        UnitGroup targetGroup = units[unitIndex];
        GameObject targetPrefab = null;
        
        //마법사 별도 처리 필요
        if (unitIndex == 0)
        {
            //0단계는 그냥 null 반환해서 기본값 유지
            if (targetGroup.upgradeState == 0) return null;

            //1단계면 기본 마법사, 2단계면 업그레이드 마법사
            targetPrefab = (targetGroup.upgradeState == 1) ? targetGroup.baseUnit : targetGroup.upgradeUnit;
        }
        else
        {
            //일반 유닛 로직, 업그레이드 상태가 0이면 기본 유닛, 아니면 업그레이드 유닛
            targetPrefab = (targetGroup.upgradeState == 0) ? targetGroup.baseUnit : targetGroup.upgradeUnit;
        }
        
        if (targetPrefab != null)
        {
            Unit unit = targetPrefab.GetComponent<Unit>();
            
            //Unit의 프로퍼티값을 가져와서 데이터 전달
            return new UnitUIData 
            {
                icon = unit.UIIcon,
                cost = unit.Cost,
                speed = unit.Speed,
                hp = unit.Hp,
                atk = unit.Atk
            };
        }
        return null;
    }
    
    //기지가 공격받았을 때 사용하는 메소드
    public void TakeDamageBase(bool isBlue, float damage)
    {
        if (isBlue)
        {
            //이미 파괴되었으면 무시
            if (BlueBaseHp <= 0) return;

            BlueBaseHp -= damage;
            
            //데미지를 받은 후 체력에 따라서 연출 진행
            if (BlueBaseHp <= 0)
            {
                //체력이 0 이하라면, 체력을 깔끔하게 0으로 만들고 파괴처리
                BlueBaseHp = 0;
                DestroyBase(true);
            }
            else
            {
                //체력이 0보다 많다면 피격연출
                StartCoroutine(BaseHitEffect(true));
            }
            //이벤트 호출
            OnBaseHpChangedEvent?.Invoke(true, BlueBaseHp, maxBaseHp);
        }
        else
        {
            if (RedBaseHp <= 0) return;

            RedBaseHp -= damage;

            if (RedBaseHp <= 0)
            {
                RedBaseHp = 0;
                DestroyBase(false);
            }
            else
            {
                StartCoroutine(BaseHitEffect(false));
            }
            OnBaseHpChangedEvent?.Invoke(false, RedBaseHp, maxBaseHp);
        }
    }

    //히트 연출용 코루틴
    private IEnumerator BaseHitEffect(bool isBlue)
    {
        if (isBlue)
        {
            if (isBlueHit) yield break; //이미 연출 중이면 중복 실행 방지
            isBlueHit = true;
            blueBaseRenderer.sprite = blueBaseImage[1]; //히트 이미지
            yield return new WaitForSeconds(0.1f);      //0.1초 대기
            if (BlueBaseHp > 0) blueBaseRenderer.sprite = blueBaseImage[0]; //기본 이미지로 복구
            isBlueHit = false;
        }
        else
        {
            if (isRedHit) yield break;
            isRedHit = true;
            redBaseRenderer.sprite = redBaseImage[1];
            yield return new WaitForSeconds(0.1f);
            if (RedBaseHp > 0) redBaseRenderer.sprite = redBaseImage[0];
            isRedHit = false;
        }
    }

    //파괴 및 엔딩 처리
    private void DestroyBase(bool isBlue)
    {
        if (isBlue)
        {
            //패배 시
            //파괴 이미지로 변경하고, 파티클 호출
            blueBaseRenderer.sprite = blueBaseImage[2];
            if (blueBaseParticle != null) blueBaseParticle.gameObject.SetActive(true);
            OnGameOverEvent?.Invoke(false);
        }
        else
        {
            //승리 시
            SaveClearData();
            redBaseRenderer.sprite = redBaseImage[2];
            if (redBaseParticle != null) redBaseParticle.gameObject.SetActive(true);
            OnGameOverEvent?.Invoke(true);
        }

        //게임 마무리
        //결과에 따른 엔딩은 UI 매니저에서 처리
        StartCoroutine(EndGame());
    }
    
    private void SaveClearData()
    {
        //난이도별로 키값 저장
        string key = "Clear_" + currentDifficulty.ToString();
    
        //해당하는 난이도 클리어 여부 저장
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
    }

    private IEnumerator EndGame()
    {
        //1초정도 대기 후 시간 멈춤
        yield return new WaitForSeconds(1f);
        audioSource.Stop();
        Time.timeScale = 0;
    }

    private void RestartGame()
    {
        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentSceneName);
    }
}