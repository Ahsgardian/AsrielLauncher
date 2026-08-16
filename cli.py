"""
Mod Manager CLI - Command-line version for containerized deployment
"""

import os
import json
import shutil
from pathlib import Path
from typing import Dict, List


class ModManager:
    def __init__(self, game_path: str, mods_folder: str = "mods"):
        self.game_path = Path(game_path)
        self.mods_folder = self.game_path / mods_folder
        self.mods_folder.mkdir(exist_ok=True, parents=True)
        self.config_file = self.mods_folder / "mods_config.json"
        self.mods = self._load_mods_config()

    def _load_mods_config(self) -> Dict:
        if self.config_file.exists():
            with open(self.config_file, 'r') as f:
                return json.load(f)
        return {"installed_mods": {}, "enabled_mods": []}

    def _save_mods_config(self):
        with open(self.config_file, 'w') as f:
            json.dump(self.mods, f, indent=2)

    def add_mod(self, mod_path: str, mod_name: str = None) -> bool:
        """Add a mod to the manager"""
        mod_src = Path(mod_path)
        if not mod_src.exists():
            print(f"Error: Path '{mod_path}' does not exist")
            return False

        if mod_name is None:
            mod_name = mod_src.name

        mod_dest = self.mods_folder / mod_name
        if mod_name in self.mods["installed_mods"]:
            print(f"Error: Mod '{mod_name}' already exists")
            return False

        try:
            if mod_src.is_dir():
                shutil.copytree(mod_src, mod_dest)
            else:
                shutil.copy2(mod_src, mod_dest)

            self.mods["installed_mods"][mod_name] = {
                "path": str(mod_dest),
                "enabled": False
            }
            self._save_mods_config()
            print(f"✓ Mod '{mod_name}' added successfully!")
            return True
        except Exception as e:
            print(f"Error adding mod: {e}")
            return False

    def enable_mod(self, mod_name: str) -> bool:
        """Enable a mod"""
        if mod_name not in self.mods["installed_mods"]:
            print(f"Error: Mod '{mod_name}' not found")
            return False

        self.mods["installed_mods"][mod_name]["enabled"] = True
        if mod_name not in self.mods["enabled_mods"]:
            self.mods["enabled_mods"].append(mod_name)
        self._save_mods_config()
        print(f"✓ Mod '{mod_name}' enabled")
        return True

    def disable_mod(self, mod_name: str) -> bool:
        """Disable a mod"""
        if mod_name not in self.mods["installed_mods"]:
            print(f"Error: Mod '{mod_name}' not found")
            return False

        self.mods["installed_mods"][mod_name]["enabled"] = False
        if mod_name in self.mods["enabled_mods"]:
            self.mods["enabled_mods"].remove(mod_name)
        self._save_mods_config()
        print(f"✓ Mod '{mod_name}' disabled")
        return True

    def remove_mod(self, mod_name: str) -> bool:
        """Remove a mod"""
        if mod_name not in self.mods["installed_mods"]:
            print(f"Error: Mod '{mod_name}' not found")
            return False

        try:
            mod_path = Path(self.mods["installed_mods"][mod_name]["path"])
            if mod_path.is_dir():
                shutil.rmtree(mod_path)
            else:
                mod_path.unlink()

            del self.mods["installed_mods"][mod_name]
            if mod_name in self.mods["enabled_mods"]:
                self.mods["enabled_mods"].remove(mod_name)
            self._save_mods_config()
            print(f"✓ Mod '{mod_name}' removed")
            return True
        except Exception as e:
            print(f"Error removing mod: {e}")
            return False

    def list_mods(self) -> List[tuple]:
        """List all mods with their status"""
        return [(name, mod["enabled"]) for name, mod in self.mods["installed_mods"].items()]

    def display_mods(self):
        """Display all mods in a formatted table"""
        mods = self.list_mods()
        if not mods:
            print("No mods installed.")
            return

        print("\n" + "="*60)
        print(f"{'Mod Name':<40} {'Status':<20}")
        print("="*60)
        for mod_name, enabled in mods:
            status = "✓ Enabled" if enabled else "Disabled"
            print(f"{mod_name:<40} {status:<20}")
        print("="*60 + "\n")


def main():
    import sys

    if len(sys.argv) < 2:
        print("Mod Manager CLI")
        print("\nUsage:")
        print("  python cli.py <game_path> list                    - List all mods")
        print("  python cli.py <game_path> add <mod_path>          - Add a mod")
        print("  python cli.py <game_path> enable <mod_name>       - Enable a mod")
        print("  python cli.py <game_path> disable <mod_name>      - Disable a mod")
        print("  python cli.py <game_path> remove <mod_name>       - Remove a mod")
        return

    game_path = sys.argv[1]
    manager = ModManager(game_path)

    if len(sys.argv) < 3:
        manager.display_mods()
        return

    command = sys.argv[2]

    if command == "list":
        manager.display_mods()
    elif command == "add" and len(sys.argv) > 3:
        mod_path = sys.argv[3]
        mod_name = sys.argv[4] if len(sys.argv) > 4 else None
        manager.add_mod(mod_path, mod_name)
    elif command == "enable" and len(sys.argv) > 3:
        manager.enable_mod(sys.argv[3])
    elif command == "disable" and len(sys.argv) > 3:
        manager.disable_mod(sys.argv[3])
    elif command == "remove" and len(sys.argv) > 3:
        manager.remove_mod(sys.argv[3])
    else:
        print(f"Unknown command: {command}")


if __name__ == "__main__":
    main()
