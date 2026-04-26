using System;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] AudioClip hitSound; //화살 피격 사운드
    [SerializeField] float speed = 10f; //날아가는 속도

    //투사체 데미지, 타겟 레이어, 방향
    private float damage;
    private int targetMask;
    private Vector2 direction;

    private bool hit;
    
    //화살 피격 이벤트
    public static event Action<AudioClip> OnProjectileHitEvent;

    //투사체가 생성될 때, 공격자가 정보를 세팅함
    public void Setup(float setDamage, Vector2 setDirection, int setTargetMask)
    {
        damage = setDamage;
        direction = setDirection;
        targetMask = setTargetMask;
        
        //생성된 후 너무 오래 지났으면 파괴
        Destroy(gameObject, 15f);
    }

    private void Update()
    {
        //지정된 방향으로 이동
        transform.Translate(direction * (speed * Time.deltaTime));

        //아직 공격 안한 투사체라면
        if (!hit)
        {
            EnemyHit();
        }
    }

    //충돌 감지
    private void EnemyHit()
    {
        RaycastHit2D enemyHit = Physics2D.Raycast(transform.position, direction, 0.4f, targetMask);
        
        //부딪힌 무언가가 있다면
        if (enemyHit.collider != null)
        {
            Unit enemyUnit = enemyHit.collider.GetComponent<Unit>();
            if (enemyUnit != null)
            {
                //부딪힌게 유닛이라면 유닛한테 데미지
                enemyUnit.TakeDamage(damage); 
                hit = true;
            }
            
            Base enemyBase = enemyHit.collider.GetComponent<Base>();
            if (enemyBase != null)
            {
                //부딪힌게 기지라면 기지한테 데미지
                GameManager.Instance.TakeDamageBase(enemyBase.IsBlueBase, damage);
                hit = true;
            }

            //무언가를 제대로 맞췄다면 파괴처리
            if (hit)
            {
                //마법은 속도가 0인걸 이용해서 조금 더 있다가 파괴
                if (speed != 0)
                {
                    //화살이 무언가에 맞은 부분이니까 여기서 이벤트 호출
                    OnProjectileHitEvent?.Invoke(hitSound);
                    Destroy(gameObject);
                }
                else
                {
                    Destroy(gameObject, 3f);
                }
            }
        }
    }
}