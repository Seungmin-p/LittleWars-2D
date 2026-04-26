using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

//난이도 관리
public enum Difficulty { Easy = 0, Normal = 1, Hard = 2 }

//유닛 버튼 하위 UI 데이터 모음
[Serializable]
public class UnitUISlot
{
    public Image characterImage;
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI atkText;
    public TextMeshProUGUI costText;
}

public class UIManager : MonoBehaviour
{    
    //게임 시작 시 비활성화, 활성화 할 목록
    [SerializeField] GameObject mainMenuPanel;
    [SerializeField] GameObject[] inGamePanel;
    
    //각 난이도별 버튼
    [SerializeField] Button easyButton;
    [SerializeField] Button normalButton;
    [SerializeField] Button hardButton;
    
    //왼쪽, 오른쪽 이동 버튼
    [SerializeField] HoldButton moveLeftButton;
    [SerializeField] HoldButton moveRightButton;
    
    //메인 메뉴 관련
    [SerializeField] GameObject mainTitle;
    [SerializeField] GameObject[] clearImages; //클리어 이미지
    
    //코스트 표시 관련 텍스트, 이미지
    [SerializeField] TextMeshProUGUI costText;
    [SerializeField] TextMeshProUGUI costShadowText;
    [SerializeField] Image costBar;
    
    //유닛 관련 버튼
    [SerializeField] Button[] upgradeButtons;
    [SerializeField] UnitUISlot[] unitUISlots;
    
    //블루, 레드팀 체력바 관련
    [SerializeField] Image blueHpBar;
    [SerializeField] TextMeshProUGUI blueHpText;
    [SerializeField] TextMeshProUGUI blueHpShadowText;
    [SerializeField] Image redHpBar;
    [SerializeField] TextMeshProUGUI redHpText;
    [SerializeField] TextMeshProUGUI redHpShadowText;
    
    //게임 결과 출력용 UI
    [SerializeField] GameObject controlSet;
    [SerializeField] GameObject victory;
    [SerializeField] GameObject defaet;
    [SerializeField] Button resetBtn;

    //블루, 레드팀 최대 체력 저장
    private float blueMaxBarWidth;
    private float redMaxBarWidth;
    
    //각 타이틀별 초기 위치
    private Vector3 originTitlePos;
    private Vector3 originVicPos;
    private Vector3 originDefPos;
    
    //게임 시작 이벤트
    public static event Action<Difficulty> OnGameStartEvent;
    
    //카메라 이동용 이벤트
    public static event Action<int> OnCameraMoveEvent;

    private void Start()
    {
        InitializeAllSlots(); //모든 유닛 버튼 데이터 설정하면서 시작
        LoadAllClearData(); //클리어 정보 불러오기
        
        if (blueHpBar != null) blueMaxBarWidth = blueHpBar.rectTransform.sizeDelta.x;
        if (redHpBar != null) redMaxBarWidth = redHpBar.rectTransform.sizeDelta.x;
        
        //세 타이틀의 위치 저장
        if (mainTitle != null) originTitlePos = mainTitle.transform.position;
        if (victory != null) originVicPos = victory.transform.position;
        if (defaet != null) originDefPos = defaet.transform.position;
    }
    
    private void Awake()
    {
        //클릭된 버튼별 난이도 게임매니저에 전달하는 이벤트들
        easyButton.onClick.AddListener(() => StartGameSequence(Difficulty.Easy));
        normalButton.onClick.AddListener(() => StartGameSequence(Difficulty.Normal));
        hardButton.onClick.AddListener(() => StartGameSequence(Difficulty.Hard));
        
        //카메라 움직임 처리 관련 이벤트들
        moveLeftButton.OnButtonDown += () => OnCameraMoveEvent?.Invoke(-1);
        moveLeftButton.OnButtonUp += () => OnCameraMoveEvent?.Invoke(0);
        moveRightButton.OnButtonDown += () => OnCameraMoveEvent?.Invoke(1);
        moveRightButton.OnButtonUp += () => OnCameraMoveEvent?.Invoke(0);
        
        //코스트 업데이트, 유닛 정보 처리용 이벤트
        GameManager.OnCostChangedEvent += UpdateCostUI;
        GameManager.OnUnitUpgradedEvent += UpdateSingleUnitSlot;
        
        //기지 체력 변경 시 호출될 이벤트
        GameManager.OnBaseHpChangedEvent += UpdateBaseHpUI;
        
        //게임 종료 시 연출을 위한 이벤트
        GameManager.OnGameOverEvent += ShowResultUI;
    }
    
    private void OnDestroy()
    {
        GameManager.OnCostChangedEvent -= UpdateCostUI;
        GameManager.OnUnitUpgradedEvent -= UpdateSingleUnitSlot;
        GameManager.OnBaseHpChangedEvent -= UpdateBaseHpUI;
        GameManager.OnGameOverEvent -= ShowResultUI;
    }

    private void Update()
    {
        //현재 활성화 된 타이틀에 대해 움직임처리
        if (mainTitle != null && mainTitle.activeSelf) TitleSinMove(mainTitle, originTitlePos);
        if (victory != null && victory.activeSelf) TitleSinMove(victory, originVicPos);
        if (defaet != null && defaet.activeSelf) TitleSinMove(defaet, originDefPos);
    }
    
    //게임 시작 시 각각 비활성화, 활성화 처리
    private void StartGameSequence(Difficulty selectedDiff)
    {
        mainMenuPanel.SetActive(false);

        foreach (GameObject panel in inGamePanel)
        {
            panel.SetActive(true);
        }

        //난이도를 전달하며 이벤트 호출
        OnGameStartEvent?.Invoke(selectedDiff);
    }
    
    //클리어 여부 확인 메소드
    private void LoadAllClearData()
    {
        //모든 난이도를 확인
        for (int i = 0; i < 3; i++)
        {
            Difficulty diff = (Difficulty)i;
            string key = "Clear_" + diff.ToString();

            //저장된 값이 1이면 클리어한 것으로 간주
            bool isCleared = PlayerPrefs.GetInt(key, 0) == 1;
        
            //이전에 만들어둔 SetClearUI 메소드 활용
            SetClearUI(diff, isCleared);
        }
    }

    //특정 난이도 클리어 이미지 활성화
    public void SetClearUI(Difficulty diff, bool isCleared)
    {
        //난이도를 인덱스로 변환해서 사용
        int index = (int)diff;

        //인덱스에 별 다른 문제가 없을 때
        if (index >= 0 && index < clearImages.Length)
        {
            //해당 인덱스 이미지 출력
            clearImages[index].SetActive(isCleared);
        }
    }
    
    //코스트 표시 업데이트
    private void UpdateCostUI(int currentCost)
    {
        if (costText != null)
        {
            //전달받은 코스트를 UI에 표시
            costShadowText.text = currentCost.ToString();
            costText.text = currentCost.ToString();
            
            if (costBar != null)
            {
                //현재 코스트에 따른 비율 계산
                float maxWidth = 150f; 
                float ratio = (float)currentCost / 10f;

                //비율에 맞춰서 이미지 크기 조절
                costBar.rectTransform.sizeDelta = new Vector2(maxWidth * ratio, costBar.rectTransform.sizeDelta.y);
            }
        }
        
        //업그레이드 가능한 버튼이 있는지 확인
        UpdateUpgradeButtons();
    }
    
    //업그레이트 가능한 버튼을 보여주는 메소드
    private void UpdateUpgradeButtons()
    {
        if (upgradeButtons.Length == 0) return;

        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            //버튼별로 업그레이드 가능한지 확인 후, 활성화 처리
            upgradeButtons[i].gameObject.SetActive(GameManager.Instance.CanUpgrade(i));
        }
    }
    
    //전체 유닛들 확인하면서 정보 업데이트
    private void InitializeAllSlots()
    {
        if (unitUISlots == null || unitUISlots.Length == 0) return;

        for (int i = 0; i < unitUISlots.Length; i++)
        {
            UpdateSingleUnitSlot(i);
        }
    }
    
    //게임 매니저에서 Unit의 정보를 가져와서 UI 업데이트 해주는 메소드
    private void UpdateSingleUnitSlot(int index)
    {
        if (index >= unitUISlots.Length) return;

        UnitUIData unitInfo = GameManager.Instance.GetUnitInfo(index);
        
        if (unitInfo != null)
        {
            UnitUISlot slot = unitUISlots[index];

            if (slot.characterImage != null) slot.characterImage.sprite = unitInfo.icon;
            if (slot.hpText != null) slot.hpText.text = unitInfo.hp.ToString();
            if (slot.atkText != null) slot.atkText.text = unitInfo.atk.ToString();
            if (slot.costText != null) slot.costText.text = unitInfo.cost.ToString();
        }
    }
    
    //전달받은 기지 체력 비율에 맞춰 UI 갱신
    private void UpdateBaseHpUI(bool isBlue, float currentHp, float maxHp)
    {
        float ratio = currentHp / maxHp;

        if (isBlue)
        {
            if (blueHpText != null) blueHpText.text = currentHp.ToString("0");
            if (blueHpShadowText != null) blueHpShadowText.text = currentHp.ToString("0");
            if (blueHpBar != null)
                blueHpBar.rectTransform.sizeDelta = new Vector2(blueMaxBarWidth * ratio, blueHpBar.rectTransform.sizeDelta.y);
        }
        else
        {
            if (redHpText != null) redHpText.text = currentHp.ToString("0");
            if (redHpShadowText != null) redHpShadowText.text = currentHp.ToString("0");
            if (redHpBar != null)
                redHpBar.rectTransform.sizeDelta = new Vector2(redMaxBarWidth * ratio, redHpBar.rectTransform.sizeDelta.y);
        }
    }
    
    //게임 엔딩
    private void ShowResultUI(bool isVictory)
    {
        //결과에 따른 오브젝트 활성화, 비활성화 처리
        if (isVictory)
        {
            victory.SetActive(true);
        }
        else
        {
            defaet.SetActive(true);
        }
        
        controlSet.SetActive(false);
        resetBtn.gameObject.SetActive(true);
    }

    private void TitleSinMove(GameObject targetObj, Vector3 originPos)
    {
        //사인 속도, 진동 폭
        float floatSpeed = 2f;
        float floatHeight = 7f; 

        //기존 위치에 사인값 처리
        float newY = originPos.y + (Mathf.Sin(Time.unscaledTime * floatSpeed) * floatHeight);
        
        targetObj.transform.position = new Vector3(originPos.x, newY, originPos.z);
    }
}