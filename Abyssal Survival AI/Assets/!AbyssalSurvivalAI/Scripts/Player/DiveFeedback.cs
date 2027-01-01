using UnityEngine;

public sealed class DiveFeedback : MonoBehaviour
{
    [SerializeField] private AudioSource speaker;
    [SerializeField] private AudioSource water;
    [SerializeField] private AudioSource pursuit;
    [SerializeField] private AudioClip switchClip;
    [SerializeField] private AudioClip rewardClip;
    [SerializeField] private AudioClip warningClip;
    [SerializeField] private PlayerController player;

    private string message;
    private float until;
    private bool low;
    private bool hunted;
    private float nextAlarm;

    public string Message => Time.time < until ? message : "";
    public bool IsWarning { get; private set; }

    public void Click()
    {
        speaker.PlayOneShot(switchClip);
    }

    public void Reward(string text)
    {
        Show(text, false);
    }

    public void Alert(string text)
    {
        Show(text, true);
    }

    private void Show(string text, bool warning)
    {
        message = text;
        until = Time.time + 2.1f;
        IsWarning = warning;
        speaker.PlayOneShot(warning ? warningClip : rewardClip);
    }

    private void AlertPursuit(bool active)
    {
        if (active && !hunted && Time.time >= nextAlarm)
        {
            nextAlarm = Time.time + 4f;
            pursuit.volume = .72f;
            pursuit.Play();
        }
        hunted = active;
        if (active || !pursuit.isPlaying)
            return;
        pursuit.volume = Mathf.MoveTowards(pursuit.volume, 0f, Time.deltaTime * 4f);
        if (pursuit.volume <= 0f)
            pursuit.Stop();
    }

    private void Update()
    {
        if (!player.IsInitialized)
            return;
        if (player.Paused)
            return;
        var shark = player.Content.Hunter;
        AlertPursuit(player.InDanger && shark && shark.Hunting && !shark.IsScared);
        water.volume = Mathf.MoveTowards(water.volume, player.IsSwimming ? 0.33f : 0.14f, Time.deltaTime);
        bool critical = player.IsSwimming && player.Survival.Oxygen <= 22f;
        if (!low && critical)
            Alert("Мало кислорода   /   К батискафу");
        low = critical;
    }
}
