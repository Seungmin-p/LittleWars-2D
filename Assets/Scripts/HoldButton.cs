using System;
using UnityEngine;
using UnityEngine.EventSystems;

//IPointerDownHandler, IPointerUpHandler 두 인터페이스를 상속받아서 버튼을 누르고있는 상태, 뗀 상태를 구별함
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    //신호 전달용 이벤트
    public event Action OnButtonDown;
    public event Action OnButtonUp;

    //버튼을 누를 때 실행
    public void OnPointerDown(PointerEventData eventData)
    {
        OnButtonDown?.Invoke();
    }

    //버튼을 뗄 때 실행
    public void OnPointerUp(PointerEventData eventData)
    {
        OnButtonUp?.Invoke();
    }
}