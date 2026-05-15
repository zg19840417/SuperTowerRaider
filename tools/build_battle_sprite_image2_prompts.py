import argparse
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "generated" / "battle-sprites" / "image2-prompts"
SHEET_OUT_DIR = OUT_DIR / "sheets"


ELEMENT_TEXT = {
    "Water": {
        "palette": "blue, cyan, silver-white",
        "details": "crystal water beads, blue trim, thin water-flow curves",
    },
    "Fire": {
        "palette": "red, orange, gold, dark bronze",
        "details": "flame-shaped trim, molten gems, scorched metal edges, small ember sparks",
    },
    "Wind": {
        "palette": "green, teal, pale gold",
        "details": "leaf-shaped cloth tabs, green gems, spiral wind curves, ribbon movement",
    },
    "Light": {
        "palette": "white, gold, pale blue, cold silver",
        "details": "holy light trim, white-gold metal, pale blue gems, small shield or blade light glyphs",
    },
    "Dark": {
        "palette": "black-purple, deep blue, cold silver, crimson glow",
        "details": "dark gems, shadow mist, violet edge light, deep red energy accents",
    },
}


SPRITES = [
    {
        "id": "char_sw_water_horus",
        "family": "Horus",
        "element": "Water",
        "original": "Qebehsenuef",
        "role": "SSR Support",
        "anchors": "falcon or bird head, long sharp beak mask, Egyptian guardian silhouette, shoulder mantle, waist cloth, talisman plates, staff, sand-wind magic",
        "pose": "raised staff support casting pose, releasing a protective mix of desert wind and water-flow energy",
    },
    {
        "id": "char_sw_fire_horus",
        "family": "Horus",
        "element": "Fire",
        "original": "Duamutef",
        "role": "SSR Defense Tank",
        "anchors": "falcon or bird head, long sharp beak mask, Egyptian guardian silhouette, heavier protective shoulder mantle, waist cloth, talisman plates, staff",
        "pose": "braced defensive stance with staff forward, one arm guarding the team, sturdy and heavy",
    },
    {
        "id": "char_sw_wind_horus",
        "family": "Horus",
        "element": "Wind",
        "original": "Imesety",
        "role": "SSR Support",
        "anchors": "falcon or bird head, long sharp beak mask, Egyptian guardian silhouette, shoulder mantle, waist cloth, talisman plates, staff, desert wind magic",
        "pose": "staff sweeping sideways, pulling a spiral of desert wind, fast support feeling",
    },
    {
        "id": "char_sw_light_horus",
        "family": "Horus",
        "element": "Light",
        "original": "Wedjat",
        "role": "LE Defense Tank",
        "anchors": "falcon or bird head, long sharp beak mask, Egyptian guardian silhouette, royal talisman plates, staff, protective sun and monarch symbols",
        "pose": "upright guardian pose, staff and talismans forming a small protective light shield",
    },
    {
        "id": "char_sw_dark_horus",
        "family": "Horus",
        "element": "Dark",
        "original": "Amduat",
        "role": "UR Support",
        "anchors": "falcon or bird head, long sharp beak mask, Egyptian underworld guardian silhouette, dark shoulder mantle, waist cloth, talisman plates, staff, shadow sand",
        "pose": "mysterious support casting pose, staff pulling dark sand around the feet",
    },
    {
        "id": "char_sw_dark_vampire_lord",
        "family": "Vampire Lord",
        "element": "Dark",
        "original": "Eirgar",
        "role": "LE Attack",
        "anchors": "pale noble vampire face, light hair, red eyes, fangs, high-collar coat, cape, jeweled brooch, bat motif, blood contract energy",
        "pose": "cape flaring, one hand summoning bats and blood-contract energy, cold predatory expression",
    },
    {
        "id": "char_sw_fire_shadow_claw",
        "family": "Shadow Claw",
        "element": "Fire",
        "original": "Bernadotte",
        "role": "UR Attack",
        "anchors": "masked or hooded assassin face, dark combat outfit, twin hand claw blades, sharp orange-red eyes, speed-focused silhouette",
        "pose": "low rushing slash pose with twin claws crossed forward, just before a three-hit blade attack",
    },
    {
        "id": "char_sw_wind_lollipop_warrior",
        "family": "Lollipop Warrior",
        "element": "Wind",
        "original": "Thomas",
        "role": "UR Attack",
        "anchors": "playful candy warrior, light hair, small big-head body, sweet ornaments, oversized lollipop hammer, lively expression",
        "pose": "two-handed swing with a giant lollipop hammer, energetic and cute but battle-ready",
    },
    {
        "id": "char_sw_light_dual_blade",
        "family": "Dual Blade",
        "element": "Light",
        "original": "Frederic",
        "role": "LE Attack",
        "anchors": "hood or head scarf, white-gold light armor, stern face, two arm or hand blades, assassin body shape, cross-slash identity",
        "pose": "crossed dual-blade ambush stance, one blade high and one blade low, clean decisive entry",
    },
]


HORUS_FAMILY_NOTE = (
    "For all Horus variants, preserve 70% to 80% shared family identity: same compact bird-headed Egyptian guardian body, "
    "large beak mask, shoulder mantle, waist cloth, talisman plates, staff, camera distance, and baseline. "
    "Use only 20% to 30% local element differences in ornaments, gems, trim, small aura, and material accents."
)


def build_prompt(sprite):
    element = ELEMENT_TEXT[sprite["element"]]
    family_note = HORUS_FAMILY_NOTE if sprite["family"] == "Horus" else ""
    return f"""Create one complete full-body pixel-art battle standee for a mobile RPG.

Original identity: Summoners War {sprite["element"]} {sprite["family"]}, awakened form {sprite["original"]}, role {sprite["role"]}. Use the original monster identity as the visual anchor, not a generic fantasy design.

Original visual anchors to preserve: {sprite["anchors"]}.
{family_note}
Element treatment: {sprite["element"]} palette using {element["palette"]}; local details include {element["details"]}. Element color is an accent and local design variation, not a simple recolor.
Pose: {sprite["pose"]}. Keep 3/4 front-side view, facing right/front-right, full body, unified invisible foot or hover baseline.

Style: polished mobile RPG pixel art, high-detail pixel character sprite, 2D pixel-art battle standee, crisp readable silhouette, clean pixel clusters, hand-painted pixel shading, limited anti-aliasing, sharp transparent-ready edges.

Proportions: compact large-head battle standee, about 2.4 to 2.7 heads tall; the head, face, eyes, mouth or beak, brows, hair, mask and head ornaments occupy about 38% to 42% of total height and remain readable at small mobile battle size. Do not use realistic long-body proportions.

Canvas: one single centered character, full body, generous padding, no cropping, no cross-cell overlap, no text, no labels, no watermark. The final image will be cut into a 384x384 transparent PNG, with the visible character filling most of the sprite area and the foot or hover baseline near y=336.

Background: perfectly flat solid #ff00ff chroma-key background only, no shadow, no floor, no gradient, no texture, no lighting variation. Keep the subject fully separated from the background.

Avoid: card illustration, smooth digital painting, realistic long-body proportions, tiny face, tiny head, generic name-only design, simple recolor, unrelated same-family variants, cropped weapons, cropped headpiece, black background."""


def build_horus_sheet_prompt():
    return """Create a single sprite sheet with 5 complete full-body pixel-art battle standees arranged in exactly 1 row x 5 columns.

Highest priority anatomy rule: every character must be a compact large-head chibi battle sprite, about 2.4 to 2.7 heads tall. The head, face, beak mask, eyes, brows, and head ornaments must occupy 38% to 42% of the character's visible height. Do not draw tall heroic proportions. Do not draw card illustration proportions. If there is a conflict, preserve the large-head 2.5-head-body proportion over costume detail and dramatic pose.

Family row: Summoners War Horus family. Fixed column order from left to right: Water Qebehsenuef, Fire Duamutef, Wind Imesety, Light Wedjat, Dark Amduat.

Use the original monster identity as the visual anchor, not generic fantasy bird mages. Preserve the Horus family identity across all five cells: same compact bird-headed Egyptian guardian body, large falcon or bird head, long sharp beak mask, shoulder mantle, waist cloth, talisman plates, staff, desert guardian silhouette, same camera distance, same body proportion, same baseline, and same 3/4 front-side view facing right/front-right.

Family consistency requirement: 70% to 80% shared identity across all five Horus variants. Use only 20% to 30% local element differences in ornaments, gems, trim, small aura, and material accents. Do not make five unrelated characters.

Hard slicing layout rule: draw five visible independent square safe boxes in one row. Each safe box represents the final 384x384 sprite area. Put exactly one complete character inside each safe box. Between safe boxes, leave a wide pure #ff00ff vertical isolation band at least 96px wide. The isolation bands must contain only flat #ff00ff background, no character pixels, no effects, no glow, no antialiasing, no particles. This visible box-and-band layout is mandatory and more important than dramatic composition.

Inside each 384x384 safe box, keep the character, staff, cape, wings, cloth, particles, aura, and every visible effect inside the box with 12px to 18px internal padding. Do not let anything touch or cross the safe box border. Keep all effects close to the body. The safe boxes may have a thin temporary cyan outline to show their boundary, but the background outside and between boxes must remain pure #ff00ff.

Safe-area composition rule: each Horus should be compact and centered. Use vertical height to fill the sprite, not horizontal spread. Keep staves close to the body, mostly vertical. Keep capes, feathers, fire, wind, water, light shields, and dark mist close to the body. No wide swirling effects, no long horizontal trails, no off-cell particles, no diagonal weapons reaching into neighboring cells.

Column 1 Water Qebehsenuef: blue, cyan, silver-white; crystal water beads, blue trim, thin water-flow curves; raised staff support casting pose, releasing a compact protective desert wind and water-flow energy that stays close to the body.
Column 2 Fire Duamutef: red, orange, gold, dark bronze; flame-shaped trim, molten gems, scorched metal edges, tiny ember sparks close to armor only; braced defensive stance with mostly vertical staff, sturdy and heavy.
Column 3 Wind Imesety: green, teal, pale gold; leaf-shaped cloth tabs, green gems, small spiral wind curves close to the body, short ribbon movement only; staff held near the body, fast support feeling.
Column 4 Light Wedjat: white, gold, pale blue, cold silver; holy light trim, white-gold metal, pale blue gems, small close-fitting shield light glyphs; upright guardian pose, staff and talismans forming a compact protective light shield.
Column 5 Dark Amduat: black-purple, deep blue, cold silver, crimson glow; dark gems, close shadow mist, subtle violet edge light, small deep red energy accents; mysterious support casting pose, staff pulling compact dark sand around the feet.

Style: polished mobile RPG pixel art, high-detail pixel character sprite, 2D pixel-art battle standee, crisp readable silhouette, clean pixel clusters, hand-painted pixel shading, limited anti-aliasing, sharp transparent-ready edges.

Proportions: compact large-head battle standees, about 2.4 to 2.7 heads tall; each head, face, eyes, beak, brows, mask and head ornaments occupy about 38% to 42% of total height and remain readable at small mobile battle size. Do not use realistic long-body proportions.

Canvas/layout: exact 1 row x 5 columns grid of five visible 384x384 safe boxes separated by wide pure #ff00ff isolation bands. One complete character per safe box, full body, no cropping, no cross-box overlap, same camera distance, same invisible foot or hover baseline. Every character and every visible effect must fit inside its own safe box.

Background: perfectly flat solid #ff00ff chroma-key background only, no shadow, no floor, no gradient, no texture, no lighting variation. Keep each subject fully separated from the background.

Avoid: card illustration, smooth digital painting, realistic long-body proportions, tiny face, tiny head, generic name-only design, simple recolor, unrelated same-family variants, cropped weapons, cropped headpiece, black background, text, labels, watermark, wide aura, wide cape, wide flame, wide wind trail, wide shadow trail, particles near grid boundaries, any visible content in forbidden margins."""


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", default="", help="Comma-separated CharacterModel ids.")
    parser.add_argument("--sheet", choices=["none", "horus"], default="none")
    args = parser.parse_args()

    if args.sheet == "horus":
        SHEET_OUT_DIR.mkdir(parents=True, exist_ok=True)
        out_path = SHEET_OUT_DIR / "horus_1x5.txt"
        out_path.write_text(build_horus_sheet_prompt() + "\n", encoding="utf-8")
        print(out_path.relative_to(ROOT))
        return

    allowed = {item.strip() for item in args.only.split(",") if item.strip()}
    sprites = [sprite for sprite in SPRITES if not allowed or sprite["id"] in allowed]
    OUT_DIR.mkdir(parents=True, exist_ok=True)

    manifest = []
    for sprite in sprites:
        prompt = build_prompt(sprite)
        out_path = OUT_DIR / f"{sprite['id']}.txt"
        out_path.write_text(prompt + "\n", encoding="utf-8")
        manifest.append(
            {
                "id": sprite["id"],
                "element": sprite["element"],
                "family": sprite["family"],
                "original": sprite["original"],
                "promptPath": str(out_path.relative_to(ROOT)).replace("\\", "/"),
            }
        )

    (OUT_DIR / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(manifest, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
