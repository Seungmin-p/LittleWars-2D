using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    //AI에 적용할 패턴
    private enum AIPattern { Pattern1, Pattern2, Pattern3 }
    
    //플레이어 정보
    [SerializeField] GameManager playerGameManager;
    
    //적군 유닛 정보
    [SerializeField] private UnitGroup[] enemyUnits;
    
    //현재 패턴, 코스트, 타이머 변수
    private AIPattern currentPattern;
    private int enemyCost = 0;
    private float costTime;
    private float costTimer;
    
    //메인메뉴 상태에서 AI 동작 제어
    private bool isGameStarted = false;
    
    private void Awake()
    {
        //UI 매니저 난이도 선택 이벤트 구독
        UIManager.OnGameStartEvent += InitializeAI;
    }
    
    private void OnDestroy()
    {
        UIManager.OnGameStartEvent -= InitializeAI;
    }
    
    //메인 메뉴에서 난이도가 선택되면 실행하면서 시작하는 메소드
    private void InitializeAI(Difficulty diff)
    {
        //난이도에 따른 코스트 속도 설정
        costTime = diff switch
        {
            Difficulty.Easy => 1.0f,
            Difficulty.Normal => 0.875f,
            Difficulty.Hard => 0.75f,
            _ => 1.0f
        };

        //타이머 및 초기 상태 세팅
        costTimer = costTime;
        currentPattern = AIPattern.Pattern1;
        
        //작동상태 변경
        isGameStarted = true; 
        
        // Debug.Log($"난이도: {diff}, AI 코스트 생성 주기: {costTime}초");
    }
    
    private void Update()
    {
        if (!isGameStarted) return;
        
        UpdateCost();
        Think();
    }
    
    //플레이어와 같은 코스트 로직
    private void UpdateCost()
    {
        if (enemyCost == 10) return;

        if (costTimer > 0)
        {
            costTimer -= Time.deltaTime;
        }
        else
        {
            if (enemyCost < 10)
            {
                enemyCost++;
                costTimer = costTime;
            }
        }
    }
    
    private void Think()
    {
        //현재 패턴 상태에 따른 행동 시작해주기
        switch (currentPattern)
        {
            case AIPattern.Pattern1:
                if (enemyCost >= 5) ExecutePattern1();
                break;
            case AIPattern.Pattern2:
                if (enemyCost >= 7) ExecutePattern2();
                break;
            case AIPattern.Pattern3:
                if (enemyCost >= 10) ExecutePattern3();
                break;
        }
    }
    
    //첫번째 패턴
    private void ExecutePattern1()
    {
        //검사(1) 또는 궁수(2) 랜덤 소환
        int rand = Random.Range(1, 3); 
        if (TrySummon(rand))
        {
            SetNextPattern();
        }
    }
    
    //두번째 패턴
    private void ExecutePattern2()
    {
        //50% 확률로 방패병(3) 소환 또는 패턴 1로 전환
        if (Random.value > 0.5f)
        {
            if (TrySummon(3)) SetNextPattern();
        }
        else
        {
            currentPattern = AIPattern.Pattern1;
        }
    }

    private void ExecutePattern3()
    {
        //50% 확률로 업그레이드 또는 패턴 2로 강제 전환
        if (Random.value > 0.5f)
        {
            int randUnit = Random.Range(0, enemyUnits.Length);
            int maxState = (randUnit == 0) ? 2 : 1;

            //업그레이드 하려는 유닛이 이미 최고 단계라면 패턴 2로 이동
            if (enemyUnits[randUnit].upgradeState >= maxState)
            {
                currentPattern = AIPattern.Pattern2;
            }
            else
            {
                //업그레이드 가능하면 10코스트 소모하여 업그레이드
                enemyCost -= 10;
                enemyUnits[randUnit].upgradeState++;
                
                //업그레이드된게 마법사라면 마법사 스폰
                if (randUnit == 0)
                {
                    SpawnWizard(enemyUnits[randUnit]);
                }
                
                SetNextPattern();
            }
        }
        else
        {
            currentPattern = AIPattern.Pattern2;
        }
    }
    
    //마법사 스폰용 메소드
    private void SpawnWizard(UnitGroup unit)
    {
        //사실 스폰이 아니라 활성화 / 비활성화
        if (unit.upgradeState == 1)
        {
            unit.baseUnit.SetActive(true);
        } 
        else if (unit.upgradeState == 2)
        {
            unit.baseUnit.SetActive(false);
            unit.upgradeUnit.SetActive(true);
        }
    }
    
    //적군 소환 메소드
    private bool TrySummon(int index)
    {
        UnitGroup group = enemyUnits[index];
        GameObject prefab = (group.upgradeState > 0) ? group.upgradeUnit : group.baseUnit;
        int spawnCost = prefab.GetComponent<Unit>().Cost;

        if (enemyCost >= spawnCost)
        {
            enemyCost -= spawnCost;
            Instantiate(prefab);
            return true;
        }
        return false;
    }

    private void SetNextPattern()
    {
        //행동 완료 후 다시 랜덤하게 패턴 지정
        currentPattern = (AIPattern)Random.Range(0, 3);
    }
}
