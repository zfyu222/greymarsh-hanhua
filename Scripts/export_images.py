"""Export the Greymarsh Unity textures and retain their source identities."""
import json
from pathlib import Path

import UnityPy


PROJECT = Path(__file__).resolve().parents[1]
DATA = PROJECT / "Game/Greymarsh_Data"
FILES = ("globalgamemanagers.assets", "sharedassets0.assets",
         "sharedassets1.assets", "resources.assets")


def main():
    output = PROJECT / "Work/textures"
    output.mkdir(parents=True, exist_ok=True)
    sidecars = tuple(DATA.glob("*.resS"))
    environment = UnityPy.load(*(str(path) for path in
        [*(DATA / name for name in FILES), *sidecars]))
    provenance = {}
    for obj in environment.objects:
        if obj.type.name != "Texture2D":
            continue
        texture = obj.parse_as_object()
        if not (texture.m_Width and texture.m_Height):
            continue
        if not texture.image_data and not (texture.m_StreamData and texture.m_StreamData.size):
            print(f"No pixel payload: {obj.assets_file.name} {obj.path_id} {texture.m_Name}")
            continue
        filename = f"{obj.assets_file.name}_{obj.path_id}.png"
        texture.image.save(output / filename)
        provenance[filename] = {
            "asset_file": obj.assets_file.name,
            "path_id": obj.path_id,
            "name": texture.m_Name,
            "width": texture.m_Width,
            "height": texture.m_Height,
        }
    (output.parent / "texture_provenance.json").write_text(
        json.dumps(provenance, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print(f"Exported {len(provenance)} textures")


if __name__ == "__main__":
    main()
