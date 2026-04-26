using UnityEngine;

public class Base : MonoBehaviour
{
    //단순히 공격 대상이 기지인지 체크하기 위한 스크립트
    //기지 팀 구별용 변수
    [SerializeField] private bool _isBlueBase; 

    // 외부에서 안전하게 읽어갈 수 있는 프로퍼티
    public bool IsBlueBase => _isBlueBase;
}
