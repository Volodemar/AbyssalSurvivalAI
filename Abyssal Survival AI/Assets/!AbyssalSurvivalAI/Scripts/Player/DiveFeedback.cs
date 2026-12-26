using UnityEngine;

public sealed class DiveFeedback : MonoBehaviour
{
    [SerializeField] private AudioSource speaker;
    [SerializeField] private AudioSource water;
    [SerializeField] private AudioClip switchClip;
    [SerializeField] private AudioClip rewardClip;
    [SerializeField] private AudioClip warningClip;
    [SerializeField] private PlayerController player;

    private string message;
    private float until;
    private bool low;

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

    private void Update()
    {
        if (!player.IsInitialized)
            return;
        water.volume = Mathf.MoveTowards(water.volume, player.IsSwimming ? 0.33f : 0.14f, Time.deltaTime);
        bool critical = player.IsSwimming && player.Survival.Oxygen <= 22f;
        if (!low && critical)
            Alert("Мало кислорода   /   К батискафу");
        low = critical;
    }
}
