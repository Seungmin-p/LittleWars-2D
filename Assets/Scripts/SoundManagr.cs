using UnityEngine;

public class SoundManager : MonoBehaviour
{
    //사운드 출력 장치
    [SerializeField] AudioSource bgmSource;
    [SerializeField] AudioSource sfxSource;

    //출력할 사운드들
    [SerializeField] AudioClip bgmClip;
    [SerializeField] AudioClip winSound;
    [SerializeField] AudioClip loseSound;
    [SerializeField] AudioClip summonSound;
    [SerializeField] AudioClip upgradeSound;

    private void Awake()
    {
        //모든 시스템 이벤트 구독
        UIManager.OnGameStartEvent += PlayBGM;
        GameManager.OnGameOverEvent += PlayGameOverSound;
        GameManager.OnUnitUpgradedEvent += PlayUpgradeSound;
        GameManager.OnUnitSummonedEvent += PlaySummonSound;
        Projectile.OnProjectileHitEvent += PlaySFX;
    }

    private void OnDestroy()
    {
        UIManager.OnGameStartEvent -= PlayBGM;
        GameManager.OnGameOverEvent -= PlayGameOverSound;
        GameManager.OnUnitUpgradedEvent -= PlayUpgradeSound;
        GameManager.OnUnitSummonedEvent -= PlaySummonSound;
        Projectile.OnProjectileHitEvent -= PlaySFX;
    }

    private void PlayBGM(Difficulty diff)
    {
        bgmSource.clip = bgmClip;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    private void PlaySFX(AudioClip clip)
    {
        if (clip != null) sfxSource.PlayOneShot(clip);
    }

    private void PlayGameOverSound(bool isVictory)
    {
        PlaySFX(isVictory ? winSound : loseSound);
        // bgmSource.Stop(); // 필요 시 배경음 중지
    }
    
    private void PlayUpgradeSound(int index)
    {
        PlaySFX(upgradeSound);
    }

    private void PlaySummonSound()
    {
        PlaySFX(summonSound);
    }
}