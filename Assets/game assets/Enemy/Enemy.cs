using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{

    [SerializeField] int goldReward = 25;
    [SerializeField] int goldPenalty = 25;
    
    Banking banking;

    /// <summary>Multiplies the gold for a kill and the loss at the castle, for bosses.</summary>
    public int Value { get; set; } = 1;

    void Start()
    {
        banking = FindObjectOfType<Banking>();
    }

    // Update is called once per frame
    public void GoldDeposit()
    {
        if(banking == null) 
        { 
            Debug.LogError("something wrong in banking");
            return; 
        }
        banking.Deposit(goldReward * Value);
        GameEffects.Text(transform.position, $"+{goldReward * Value}", UiKit.Gold);
    }

    public void GoldWithdraw()
    {
        if(banking == null) 
        {
            Debug.LogError("something wrong in banking");
            return; 
        }

        GameAudio.Play(Sound.CastleHit);
        GameEffects.Text(transform.position, $"-{goldPenalty * Value}", UiKit.Danger);
        if (GameHud.Instance != null) GameHud.Instance.Toast($"An enemy reached the castle!  -{goldPenalty * Value} gold", UiKit.Danger);

        banking.Withdraw(goldPenalty * Value);
    }
}
