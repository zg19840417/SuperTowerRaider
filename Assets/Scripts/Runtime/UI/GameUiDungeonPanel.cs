using System;
using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Tower;
using UnityEngine;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private string FormatDungeonRewards(RewardResult rewards)
        {
            if (rewards == null)
            {
                return "0";
            }

            var parts = new List<string>();
            if (rewards.Diamond > 0)
            {
                parts.Add(Tr("TXT_UI_CURRENCY_DIAMOND") + " x" + GameUiDisplayRules.FormatLargeNumber(rewards.Diamond));
            }

            if (rewards.Gold > 0)
            {
                parts.Add(Tr("TXT_UI_CURRENCY_GOLD") + " x" + GameUiDisplayRules.FormatLargeNumber(rewards.Gold));
            }

            foreach (var reward in rewards.Inscriptions)
            {
                var inscription = reward == null ? null : reward.Inscription;
                if (inscription == null)
                {
                    continue;
                }

                parts.Add(FormatInscriptionName(inscription) + " x1");
            }

            return parts.Count == 0 ? "0" : string.Join("  ", parts);
        }

        private IEnumerator PlayResolvedBattle(TowerRunResult run, bool boss, RewardResult rewards)
        {
            yield return PlayResolvedBattle(run, boss, rewards, false);
        }

        private IEnumerator PlayResolvedBattle(TowerRunResult run, bool boss, RewardResult rewards, bool keepTimer)
        {
            if (run == null || run.Battle == null)
            {
                yield break;
            }

            activeBattle = run;
            ClearPersistentCorpseLootDrops();
            CaptureBattleHpSnapshot(run.Battle);
            ResetBattleRuntimeStats(run.Battle);
            bossBattleActive = boss;
            battlePlaying = true;
            battlePreparing = true;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            if (!keepTimer || battleTimerRemaining <= 0f)
            {
                battleTimerRemaining = BattleTimeLimitSeconds;
            }
            displayRound = BattlePrepareSeconds;
            RefreshAutoTowerUi();
            EnsureActiveBattleViews(run.Battle);

            var entryNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_ENTER"), null, 1.25f));
            yield return AnimateEnemyBattleEntry();
            yield return entryNotice;
            yield return ShowPreBattleFaceOffChatter();

            battlePreparing = false;
            displayRound = 1;
            if (battleRoundText != null)
            {
                battleRoundText.text = GetBattleRoundLabel();
            }

            yield return AnimateBattle(run.Battle);

            var timedOut = battleTimeLimitReached;
            var playerWon = !timedOut && run.Battle.Status == BattleResultStatus.PlayerWin;
            lastBattlePlayerWon = playerWon;
            lastBattleWasBoss = boss;
            RefreshStatus();
            if (!playerWon)
            {
                var defeatNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_LOSE"), null, 1.8f));
                yield return AnimateBattleDefeatFade();
                yield return defeatNotice;
            }
            else
            {
                yield return ShowBattleHudNotice(Tr("TXT_UI_BATTLE_WIN"), rewards, 1.8f);
            }

            ClearPersistentCorpseLootDrops();
            activeBattle = null;
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            battleStatsByUnitId.Clear();
            StopBattleActionGaugeAnimations();
            bossBattleActive = false;
            battlePlaying = false;
            battlePreparing = false;
            battleInterrupted = false;
            battleTimeLimitReached = keepTimer && timedOut;
            if (!keepTimer)
            {
                battleTimerRemaining = 0f;
            }
            displayRound = 0;
            RefreshAutoTowerUi();
            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(TowerTravelSeconds));
        }
    }
}
