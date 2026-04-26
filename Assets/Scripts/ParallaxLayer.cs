using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    //카메라 이동을 얼마나 따라갈지 결정(1은 있는 그대로를 의미함)
    [SerializeField] float parallaxMultiplier = 1;

    //카메라의 트랜스폼, 위치
    //Transform은 클래스(참조타입)이기 때문에, 카메라의 위치를 한번 연결하면 실시간으로 계속 파악 가능
    private Transform cameraTransform;
    private Vector3 lastCameraPosition;

    private void Start()
    {
        //카메라 위치 정보 확보하기
        cameraTransform = Camera.main.transform;
        lastCameraPosition = cameraTransform.position;
    }

    //카메라 따라 이동
    private void LateUpdate()
    {
        //카메라가 이전 위치에 비해 얼마나 움직였는지 계산
        Vector3 deltaMovement = cameraTransform.position - lastCameraPosition;

        //계산한 값과, 카메라의 이동을 따라갈 값을 곱하여 배경 위치 변경
        transform.position += new Vector3(deltaMovement.x * parallaxMultiplier, 0, 0);

        //카메라 위치 재기록
        lastCameraPosition = cameraTransform.position;
    }
}