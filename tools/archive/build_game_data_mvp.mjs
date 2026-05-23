import { spawnSync } from "node:child_process";

const result = spawnSync("python", ["tools/build_game_data_mvp.py"], {
  stdio: "inherit",
  shell: true,
});

process.exit(result.status ?? 1);
