# Chapter Map Tutorial Refactor Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Rebuild the forced beginner tutorial around the chapter map flow instead of the legacy auto-tower stage flow.

**Architecture:** Keep the current tutorial overlay, bubble, hand pointer, dynamic RectTransform anchor, and drag feedback infrastructure. Replace the tutorial script and gating rules with chapter-aware actions that point at village, wild-node, dungeon, team, character, and equipment UI states. Preserve the old tower combat/reward regression tests until their data sources are formally retired, but stop using tower stage number as the tutorial driver.

**Tech Stack:** Unity uGUI C#, `GameUiRoot` partial UI modules, `ChapterService`, generated Excel/JSON data from `tools/build_game_data_mvp.py`, language text IDs.

---

## Current Effective Rules

- The active beginner flow must teach the new map loop: chapter map, region interior, NPC task interaction, wild-node挂机, dungeon entry, and returning to the world state.
- The party is represented on maps by the summoner avatar plus party count. Combat expands into actual battle units.
- A chapter map has a friendly settlement, six family wild regions, and one tower dungeon entrance. Region interiors are the shared entry point for village, wild-node, and dungeon interactions.
- The tutorial must still teach the old core progression skills, but through new map contexts:
  - party expands from 2 to 5 members;
  - team page supports entering battle members and changing formation by real drag;
  - character growth includes upgrading, equipment acquisition, wearing equipment, six-piece breakthrough;
  - map progression includes current task marker, unlocking nodes, and chapter task chain;
  - wild-node挂机 starts from region interior;
  - tower dungeon starts from the tower region interior and then hides the world/chapter map.
- Player-visible text must be in `LanguageText`.
- Data changes must start in `tools/build_game_data_mvp.py`, then regenerate exported data.
- UI changes must avoid expanding `GameUiRoot.cs` with page-level builders and must pass `tools/check_game_ui_root_growth.py`.

## Conflicts To Remove

- `DisableForcedTutorialForChapterMapPlaytest` currently bypasses forced tutorial whenever chapter map data exists. This was useful for map playtest but now blocks the requested tutorial.
- Existing tutorial steps 1-39 are keyed to tower stages, boss clears, and next-stage buttons. This conflicts with chapter map progression.
- Existing docs still describe "first 6 stages forced tutorial, stage 7 adventure diary". That should be replaced by "chapter one guided task chain".

## Target Tutorial Spine

| Phase | Purpose | Main UI | Completion Signal |
|---|---|---|---|
| 1 | Understand current objective and village task | Chapter map and village interior | `task_forest_report` accepted/completed |
| 2 | Open wild region and start挂机 | Hellhound wild interior | First hellhound wild battle started |
| 3 | Understand combat and first rewards | Battle presentation | First wild boss clear and weapon/top/bottom rewards obtained |
| 4 | Upgrade and manually equip first character | Battle character detail / equipment picker | Vagabond reaches Lv.5 and has 3 defense pieces |
| 5 | Add third member and explain support | Quest progression / battle detail | Water Howl obtained, Lv.5, 3 support pieces |
| 6 | Add attacker and explain attack role | Battle detail | Fire Hellhound Lv.5, 3 attack pieces |
| 7 | Add frontliner and change formation | Team page | Fire Warbear dragged to middle front |
| 8 | Enable speed/stat tools | Battle presentation | 2x display and statistics opened once |
| 9 | Gather six pieces and breakthrough | Character detail | Vagabond reaches Lv.10 after six-piece breakthrough |
| 10 | Fill fifth member | Battle detail | Wind Imp obtained, Lv.5, 3 attack pieces |
| 11 | Use dungeon entrance | Chapter tower interior | Dungeon entry action invoked |
| 12 | End forced tutorial | Quest/map | Forced tutorial complete; bottom nav unlocked |

## Implementation Tasks

### Task 1: Document And Disable Old Bypass

**Files:**
- Modify: `Assets/Scripts/Runtime/UI/GameUiRoot.cs`
- Modify: `docs/AI_CONTEXT.md`

**Steps:**
1. Change `DisableForcedTutorialForChapterMapPlaytest` to false or remove the bypass from `IsTutorialFullyUnlocked`.
2. Update context text so the current tutorial is chapter-one guided flow, not first-six-stage training flow.
3. Run `python tools/check_game_ui_root_growth.py`.
4. Run `git diff --check`.
5. Commit only these files.

### Task 2: Add Chapter Tutorial Actions

**Files:**
- Modify: `Assets/Scripts/Runtime/UI/GameUiRoot.cs`
- Modify: `Assets/Scripts/Runtime/UI/GameUiTutorialPanel.cs`

**Steps:**
1. Add action kinds for chapter map targets: open village, interact NPC, start wild挂机, open dungeon node, enter dungeon.
2. Add dynamic anchor resolution for named RectTransforms emitted by `GameUiWorldMapPanel`.
3. Keep existing character, equipment, stats, speed, and team drag actions.
4. Run compile-oriented smoke validation if available, then UI root growth and diff checks.
5. Commit.

### Task 3: Expose Real Chapter Tutorial Anchors

**Files:**
- Modify: `Assets/Scripts/Runtime/UI/GameUiWorldMapPanel.cs`

**Steps:**
1. Name chapter node button RectTransforms with stable tutorial names:
   - `TutorialChapterNode_Village`
   - `TutorialChapterNode_Hellhound`
   - `TutorialChapterNode_Dungeon`
2. Name interior action RectTransforms:
   - `TutorialChapterNpc_Elder`
   - `TutorialChapterAction_IdleBattle`
   - `TutorialChapterAction_EnterDungeon`
3. Ensure these names exist only when the controls are truly visible and clickable.
4. Run UI root growth and diff checks.
5. Commit.

### Task 4: Replace Step Script With Chapter-One Flow

**Files:**
- Modify: `Assets/Scripts/Runtime/UI/GameUiTutorialPanel.cs`
- Modify: `tools/build_game_data_mvp.py`

**Steps:**
1. Replace the old 39-step tower script with the 12-phase chapter script.
2. Keep granular steps where one phase requires multiple clicks, especially manual equipment and team drag.
3. Add new `TXT_TUTORIAL_CHAPTER_*` language IDs.
4. Regenerate game data through the project data generation/export workflow.
5. Run smoke tests that cover chapter progression and tutorial milestones.
6. Commit generated source/data files together.

### Task 5: Retarget Progress Gates

**Files:**
- Modify: `Assets/Scripts/Runtime/UI/GameUiTutorialPanel.cs`
- Modify: `Assets/Scripts/Runtime/Smoke/GameRuntimeRegressionSuite.cs`

**Steps:**
1. Replace `CurrentStage`, `StageProgress`, and `TowerNextStageReady` gates with chapter task/wild/dungeon state gates.
2. Keep equipment and character level gates.
3. Add tests for:
   - tutorial not bypassed when chapter map exists;
   - first village objective advances;
   - hellhound wild clear unlocks next tutorial segment;
   - team drag tutorial still requires real move;
   - tutorial completion persists.
4. Commit.

### Task 6: First Runtime QA Pass

**Files:**
- Modify only if bugs are found.

**Steps:**
1. Start a fresh account.
2. Follow the tutorial through village, hellhound挂机, first equipment, and team drag.
3. Capture notes for any target drift, hidden controls, blocked clicks, or incorrect text.
4. Fix only P0 blockers in this pass.
5. Run `python tools/check_game_ui_root_growth.py`, relevant smoke tests, and `git diff --check`.
6. Commit.

## Verification Checklist

- Fresh account does not auto-skip tutorial on chapter map.
- Tutorial hand points at visible real controls, not dead coordinates.
- Map tutorial never asks for "next stage" or "第 X 层".
- Village NPC interaction uses chapter interior flow.
- Wild挂机 starts from wild-node interior.
- Battle presentation remains usable while tutorial pauses/resumes.
- Equipment tutorial can complete with first chapter rewards.
- Team drag tutorial requires visible drag feedback and real target drop.
- Dungeon tutorial starts from tower region interior.
- Unlock-all button remains visible and persists.

