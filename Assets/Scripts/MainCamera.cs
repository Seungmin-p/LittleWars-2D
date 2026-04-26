using UnityEngine;

public class MainCamera : MonoBehaviour
{

    [SerializeField] private float moveSpeed = 2f; //카메라 이동 속도
    [SerializeField] private float minX = -2f; //왼쪽 이동 한계
    [SerializeField] private float maxX = 2f;  //오른쪽 이동 한계

    //현재 이동해야 할 방향 (-1: 왼쪽, 0: 정지, 1: 오른쪽)
    private int currentDirection = 0; 

    private void Awake()
    {
        //UI 매니저의 카메라 이동 관련 이벤트 구독
        UIManager.OnCameraMoveEvent += SetMoveDirection;
    }

    private void OnDestroy()
    {
        UIManager.OnCameraMoveEvent -= SetMoveDirection;
    }

    //이벤트 호출 시 현재 이동 방향 확보
    private void SetMoveDirection(int direction)
    {
        currentDirection = direction;
    }

    //카메라 이동 처리
    private void LateUpdate()
    {
        //이동 방향이 0이 아닌 경우
        if (currentDirection != 0)
        {
            //현재 위치에서 방향과 속도를 곱해 다음 위치를 가져옴
            float newX = transform.position.x + (currentDirection * moveSpeed * Time.deltaTime);

            //Clamp를 이용하여 최소, 최대치 제한
            newX = Mathf.Clamp(newX, minX, maxX);

            //카메라 움직임처리
            transform.position = new Vector3(newX, transform.position.y, transform.position.z);
        }
    }
}
