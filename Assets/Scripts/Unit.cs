using System;
using UnityEngine;
using Random = UnityEngine.Random;

public enum UnitClass { Sword, Range, Guard, Wizard } //유닛의 클래스
public enum UnitState { Move, Attack, Hit, Dead, Stop } //유닛의 상태

public class Unit : MonoBehaviour
{
    [SerializeField] Animator anim;
    [SerializeField] ParticleSystem particle;
    [SerializeField] Collider2D col;
    [SerializeField] SpriteRenderer render;
    [SerializeField] GameObject projectile;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip attackAudioClip;
    [SerializeField] UnitClass unitClass;
    [SerializeField] UnitState currentState = UnitState.Stop;
    [SerializeField] private Sprite _uiIcon; 
    [SerializeField] private int _cost;
    [SerializeField] float _speed;
    [SerializeField] float _hp;
    [SerializeField] float _atk;
    
    //UI, 게임매니저의 데이터 확인용 프로퍼티
    public Sprite UIIcon => _uiIcon;
    public int Cost => _cost;
    public float Speed => _speed;
    public float Hp => _hp;
    public float Atk => _atk;

    //레이캐스트를 위한 적군이 있는 방향, 사거리, 적군 레이어, 아군 레이어
    private Vector2 enemydirection;
    private float myRange;
    private int enemyMask;
    private int teamMask;
    
    //각 목적에 맞는 타이머용 변수
    private float attackTimer;
    private float stopTimer;
    
    //내가 공격하려 하는 적, 기지
    private Unit currentTarget;
    private Base currentBaseTarget;

    private void Start()
    {
        if (gameObject.layer == LayerMask.NameToLayer("Blue"))
        {
            //블루팀에 설정할 내용
            enemydirection = Vector2.right;
            enemyMask = LayerMask.GetMask("Red");
            teamMask = LayerMask.GetMask("Blue");
        }
        else
        {
            //레드팀에 설정할 내용
            enemydirection = Vector2.left;
            enemyMask = LayerMask.GetMask("Blue");
            teamMask = LayerMask.GetMask("Red");
        }

        // switch (unitClass)
        // {
        //     case UnitClass.Sword:
        //     case UnitClass.Guard:
        //         myRange = 0.7f;
        //         break;
        //     case UnitClass.Range:
        //         myRange = 2.5f;
        //         break;
        //     case UnitClass.Wizard:
        //         myRange = 3.5f;
        //         break;
        //     case UnitClass.Bullet:
        //         myRange = 0.4f;
        //         break;
        // }
        
        //Switch Expression 이용해서 처리해보기
        myRange = unitClass switch
        {
            UnitClass.Sword or UnitClass.Guard => 0.7f,
            UnitClass.Range => 2.5f,
            UnitClass.Wizard => 3.5f,
            // UnitClass.Bullet => 0.4f,
            _ => 0f
        };
    }
    
    // Update is called once per frame
    private void Update()
    {
        //죽은 상태면 return
        if (currentState == UnitState.Dead) return;

        Think(); //상황 판단
        Act();   //행동
    }
    
    //클래스별로 별도의 로직을 갖게 해줌
    protected virtual void Think()
    {
        //현재 공격중인 상태에서는 다른 판단을 잠깐 멈추고 타이머가 끝날 때 까지 기다림
        if (currentState == UnitState.Attack)
        {
            return; 
        }
        
        //사거리 내에 적이 있는지 판단
        RaycastHit2D enemyHit = Physics2D.Raycast(transform.position, enemydirection, myRange, enemyMask);
        
        //바로 앞에 아군이 있는지도 판단
        RaycastHit2D teamHit = Physics2D.Raycast(transform.position, enemydirection, 0.3f, teamMask);
        
        if (enemyHit.collider != null)
        {
            //사거리 내 적을 발견한 경우
            //먼저 유닛인지 확인
            Unit targetUnit = enemyHit.collider.GetComponent<Unit>();
            if (targetUnit != null)
            {
                //유닛인 경우 그에 맞춰 타겟지정하고 공격상태 전환 후 반환
                currentTarget = targetUnit;
                currentBaseTarget = null;
                ChangeState(UnitState.Attack);
                return;
            }

            //유닛이 아니라면 기지인지 확인
            Base targetBase = enemyHit.collider.GetComponent<Base>();
            if (targetBase != null)
            {
                //기지인 경우 그에 맞춰 타겟 지정, 공격상태 전환
                currentBaseTarget = targetBase;
                currentTarget = null;
                ChangeState(UnitState.Attack);
            }
        }
        else if (teamHit.collider != null)
        {
            //바로 앞에 아군이 있다면 멈추기
            ChangeState(UnitState.Stop);
        }
        else
        {
            //앞에 아무도 없다면, 이동처리
            if (particle != null)
            {
                ChangeState(UnitState.Move);
            }
        }
    }
    
    //상태 변환용 메소드
    protected virtual void ChangeState(UnitState newState)
    {
        //이미 그 상태라면 무시
        if (currentState == newState) return;

        //상태 변경
        currentState = newState;

        //상태 변경 시 1회성 연출
        if (currentState == UnitState.Move)
        {
            //마법사는 움직일 필요가 없음
            if (unitClass == UnitClass.Wizard)
            {
                ChangeState(UnitState.Stop);
            }
            else
            {
                //움직임 상태로 변경한다면..
                anim.SetTrigger("doMove");
                particle.Play();
            }
        }
        else if (currentState == UnitState.Attack)
        {
            //직업별로 공격처리 진행 필요
            Attack();
        }
        else if (currentState == UnitState.Stop)
        {
            anim.SetTrigger("doStop");
            StopParticle();
            stopTimer = 0.5f;
        } 
        // else if (currentState == UnitState.Hit)
        // {
        //     anim.SetTrigger("doHit");
        //     particle.Stop();
        // } 
        else if (currentState == UnitState.Dead)
        {
            anim.SetTrigger("doDie");
            //콜라이더 비활성화, 레이어 낮추기, 3초 후 객체 삭제
            col.enabled = false;
            render.sortingOrder = 1;
            Destroy(gameObject, 3f);
        }
    }

    protected virtual void Act()
    {
        if (currentState == UnitState.Move)
        {
            transform.position = new Vector3(transform.position.x + (Time.deltaTime * _speed), transform.position.y, transform.position.z);
        } 
        else if (currentState == UnitState.Attack)
        {
            //공격 타이머가 끝나면 다시 이동판정으로 돌려서 공격 판단이 가능하도록 처리
            if (attackTimer > 0)
            {
                attackTimer -= Time.deltaTime;
            }
            else
            {
                ChangeState(UnitState.Move);
            }
        }
        else if (currentState == UnitState.Stop)
        {
            //스탑 타이머가 끝나면 다시 이동판정으로 돌려서 공격 판단이 가능하도록 처리
            if (stopTimer > 0)
            {
                stopTimer -= Time.deltaTime;
            }
            else
            {
                ChangeState(UnitState.Move);
            }
        }
    }

    private void StopParticle()
    {
        if( particle != null )
            particle.Stop();
    }

    //공격 상태로 변경되었을 때 호출되는 메소드
    private void Attack()
    {
        //상태 변경 및 타이머 작동
        anim.SetTrigger("doAttack");
        StopParticle();
        attackTimer = Random.Range(0.8f, 1.2f);
        
        //공격 사운드 재생
        audioSource.clip = attackAudioClip;
        audioSource.Play();

        //공격 대상이 유닛이라면
        if (currentTarget != null)
        {
            if (unitClass == UnitClass.Sword || unitClass == UnitClass.Guard)
            {
                //근접 유닛이라면 공격력 기반으로 공격을 맞은 상대한테 데미지를 줌
                currentTarget.TakeDamage(_atk);
            }
            else
            {
                //궁수나 마법사인 경우
                SpawnProjectile(currentTarget.transform.position);
            }
        } 
        //공격 대상이 기지라면
        else if (currentBaseTarget != null)
        {
            if (unitClass == UnitClass.Sword || unitClass == UnitClass.Guard)
            {
                //근접 유닛이라면 공격력 기반으로 기지한테 데미지
                GameManager.Instance.TakeDamageBase(currentBaseTarget.IsBlueBase, _atk);
            }
            else
            {
                //궁수나 마법사인 경우
                SpawnProjectile(currentBaseTarget.transform.position);
            }
        }
    }
    
    //원거리 공격 처리용 메소드
    private void SpawnProjectile(Vector3 targetPos)
    {
        Vector3 spawnPos = (unitClass == UnitClass.Range) ? transform.position + new Vector3(0, 0.3f, 0) : targetPos;
        GameObject bulletObj = Instantiate(projectile, spawnPos, Quaternion.identity);
        bulletObj.GetComponent<Projectile>().Setup(_atk, enemydirection, enemyMask);
    }

    //데미지를 받고, 그 결과에 따른 상태 변경
    public void TakeDamage(float damage)
    {
        if (currentState == UnitState.Dead) return;
        
        _hp -= damage;
        
        if (_hp <= 0)
        {
            ChangeState(UnitState.Dead); //체력이 없으면 죽음
        }
        else
        {
            // ChangeState(UnitState.Hit);
            //체력이 남으면 피격 모션 호출
            //피격 경직을 넣고싶지 않기에 피격 상태 또한 이용할 필요가 없음
            anim.SetTrigger("doHit");
            StopParticle();
        }
    }
}
