"""
Mod Manager - A mod management tool with Steam integration
3-panel layout: Left (Steam games), Center (Mods), Right (Details/Options)
"""

import os
import json
import shutil
import subprocess
from pathlib import Path
from typing import Dict, List
import tkinter as tk
from tkinter import filedialog, messagebox, ttk
import winreg


class SteamManager:
    """Read Steam library and game information"""
    
    @staticmethod
    def get_steam_path() -> Path:
        """Get Steam installation path from registry"""
        try:
            with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam") as key:
                steam_path = winreg.QueryValueEx(key, "SteamPath")[0]
                return Path(steam_path)
        except:
            return None

    @staticmethod
    def get_game_libraries(steam_path: Path) -> List[Path]:
        """Get all game library folders"""
        libraries = [steam_path / "steamapps"]
        
        # Check libraryfolders.vdf for additional libraries
        vdf_path = steam_path / "steamapps" / "libraryfolders.vdf"
        if vdf_path.exists():
            try:
                with open(vdf_path, 'r', encoding='utf-8', errors='ignore') as f:
                    for line in f:
                        if '"path"' in line.lower():
                            path_str = line.split('"')[-2]
                            lib_path = Path(path_str) / "steamapps"
                            if lib_path.exists():
                                libraries.append(lib_path)
            except:
                pass
        
        return libraries

    @staticmethod
    def get_installed_games(steam_path: Path) -> Dict[str, Path]:
        """Scan for installed games and return {game_name: game_path}"""
        games = {}
        
        if not steam_path:
            return games
        
        libraries = SteamManager.get_game_libraries(steam_path)
        
        for library in libraries:
            if not library.exists():
                continue
            
            for item in library.iterdir():
                manifest = item / "steamapps" / "appmanifest.acf" if (item / "steamapps").exists() else item / "appmanifest.acf"
                if manifest.exists():
                    try:
                        with open(manifest, 'r', encoding='utf-8', errors='ignore') as f:
                            for line in f:
                                if '"name"' in line:
                                    game_name = line.split('"')[-2]
                                    games[game_name] = item
                                    break
                    except:
                        pass
        
        return games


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
        mod_src = Path(mod_path)
        if not mod_src.exists():
            return False

        if mod_name is None:
            mod_name = mod_src.name

        mod_dest = self.mods_folder / mod_name
        if mod_name in self.mods["installed_mods"]:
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
            return True
        except Exception as e:
            print(f"Error adding mod: {e}")
            return False

    def enable_mod(self, mod_name: str) -> bool:
        if mod_name not in self.mods["installed_mods"]:
            return False

        self.mods["installed_mods"][mod_name]["enabled"] = True
        if mod_name not in self.mods["enabled_mods"]:
            self.mods["enabled_mods"].append(mod_name)
        self._save_mods_config()
        return True

    def disable_mod(self, mod_name: str) -> bool:
        if mod_name not in self.mods["installed_mods"]:
            return False

        self.mods["installed_mods"][mod_name]["enabled"] = False
        if mod_name in self.mods["enabled_mods"]:
            self.mods["enabled_mods"].remove(mod_name)
        self._save_mods_config()
        return True

    def remove_mod(self, mod_name: str) -> bool:
        if mod_name not in self.mods["installed_mods"]:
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
            return True
        except Exception as e:
            print(f"Error removing mod: {e}")
            return False

    def list_mods(self) -> List[tuple]:
        return [(name, mod["enabled"]) for name, mod in self.mods["installed_mods"].items()]


class ModManagerGUI:
    def __init__(self, root):
        self.root = root
        self.root.title("Asriel Launcher - Mod Manager")
        self.root.geometry("1200x700")
        
        self.current_manager = None
        self.current_game_path = None
        self.steam_games = {}
        self.setup_ui()
        self.load_steam_games()

    def setup_ui(self):
        """Setup 3-panel layout: Left (games), Center (mods), Right (options)"""
        
        # Main container
        main_frame = ttk.Frame(self.root)
        main_frame.pack(fill="both", expand=True, padx=5, pady=5)
        
        # LEFT PANEL - Steam Games
        left_frame = ttk.LabelFrame(main_frame, text="Steam Library", padding=10)
        left_frame.pack(side="left", fill="both", expand=False, padx=5)
        left_frame.configure(width=250)
        
        ttk.Label(left_frame, text="Installed Games:", font=("Arial", 10, "bold")).pack(anchor="w")
        
        # Scrollbar for games
        scroll_games = ttk.Scrollbar(left_frame)
        scroll_games.pack(side="right", fill="y")
        
        self.games_list = tk.Listbox(left_frame, yscrollcommand=scroll_games.set, height=30, width=30)
        self.games_list.pack(fill="both", expand=True, pady=5)
        self.games_list.bind("<<ListboxSelect>>", self.on_game_selected)
        scroll_games.config(command=self.games_list.yview)
        
        # CENTER PANEL - Mods
        center_frame = ttk.LabelFrame(main_frame, text="Installed Mods", padding=10)
        center_frame.pack(side="left", fill="both", expand=True, padx=5)
        
        # Mod buttons
        mod_button_frame = ttk.Frame(center_frame)
        mod_button_frame.pack(fill="x", pady=5)
        
        ttk.Button(mod_button_frame, text="Add Mod", command=self.add_mod).pack(side="left", padx=3)
        ttk.Button(mod_button_frame, text="Remove", command=self.remove_mod).pack(side="left", padx=3)
        ttk.Button(mod_button_frame, text="Refresh", command=self.refresh_mods_list).pack(side="left", padx=3)
        
        # Mod list
        scroll_mods = ttk.Scrollbar(center_frame)
        scroll_mods.pack(side="right", fill="y")
        
        self.mods_tree = ttk.Treeview(center_frame, columns=("Status",), yscrollcommand=scroll_mods.set, height=28)
        self.mods_tree.column("#0", width=200)
        self.mods_tree.column("Status", width=80)
        self.mods_tree.heading("#0", text="Mod Name")
        self.mods_tree.heading("Status", text="Status")
        self.mods_tree.pack(fill="both", expand=True)
        self.mods_tree.bind("<Double-1>", self.toggle_mod)
        scroll_mods.config(command=self.mods_tree.yview)
        
        # RIGHT PANEL - Details/Options
        right_frame = ttk.LabelFrame(main_frame, text="Details", padding=10)
        right_frame.pack(side="left", fill="both", expand=False, padx=5)
        right_frame.configure(width=220)
        
        ttk.Label(right_frame, text="Game Info:", font=("Arial", 10, "bold")).pack(anchor="w", pady=5)
        
        self.game_info_text = tk.Text(right_frame, width=25, height=15, wrap="word")
        self.game_info_text.pack(fill="both", expand=True, pady=5)
        self.game_info_text.config(state="disabled")
        
        # Custom game path button
        ttk.Button(right_frame, text="Browse Game Folder", command=self.browse_game_folder).pack(fill="x", pady=5)
        
        ttk.Label(right_frame, text="Stats:", font=("Arial", 9, "bold")).pack(anchor="w", pady=5)
        
        self.stats_text = tk.Text(right_frame, width=25, height=8, wrap="word")
        self.stats_text.pack(fill="both", expand=True)
        self.stats_text.config(state="disabled")

    def load_steam_games(self):
        """Load Steam games in background"""
        steam_path = SteamManager.get_steam_path()
        if steam_path:
            self.steam_games = SteamManager.get_installed_games(steam_path)
            for game_name in sorted(self.steam_games.keys()):
                self.games_list.insert("end", game_name)
        else:
            self.games_list.insert("end", "[Steam not found]")

    def on_game_selected(self, event):
        """Handle game selection from list"""
        selection = self.games_list.curselection()
        if not selection:
            return
        
        game_name = self.games_list.get(selection[0])
        if game_name == "[Steam not found]":
            return
        
        game_path = self.steam_games.get(game_name)
        if game_path:
            self.current_game_path = game_path
            self.current_manager = ModManager(str(game_path))
            
            self.update_game_info(game_name, game_path)
            self.refresh_mods_list()

    def update_game_info(self, game_name: str, game_path: Path):
        """Update right panel with game info"""
        self.game_info_text.config(state="normal")
        self.game_info_text.delete("1.0", "end")
        self.game_info_text.insert("end", f"Game: {game_name}\n\n")
        self.game_info_text.insert("end", f"Path:\n{game_path}\n")
        self.game_info_text.config(state="disabled")
        
        # Update stats
        if self.current_manager:
            mods_count = len(self.current_manager.mods["installed_mods"])
            enabled_count = len(self.current_manager.mods["enabled_mods"])
            
            self.stats_text.config(state="normal")
            self.stats_text.delete("1.0", "end")
            self.stats_text.insert("end", f"Total Mods: {mods_count}\n")
            self.stats_text.insert("end", f"Enabled: {enabled_count}\n")
            self.stats_text.insert("end", f"Disabled: {mods_count - enabled_count}")
            self.stats_text.config(state="disabled")

    def browse_game_folder(self):
        """Browse for custom game folder"""
        path = filedialog.askdirectory(title="Select game folder")
        if path:
            self.current_game_path = Path(path)
            self.current_manager = ModManager(path)
            self.update_game_info("Custom Game", Path(path))
            self.refresh_mods_list()

    def add_mod(self):
        """Add mod dialog"""
        if not self.current_manager:
            messagebox.showwarning("Warning", "Please select a game first.")
            return
        
        file_path = filedialog.askopenfilename(title="Select mod file or folder")
        if file_path:
            mod_name = Path(file_path).name
            if self.current_manager.add_mod(file_path, mod_name):
                messagebox.showinfo("Success", f"Mod '{mod_name}' added!")
                self.refresh_mods_list()
            else:
                messagebox.showerror("Error", "Failed to add mod or it already exists.")

    def remove_mod(self):
        """Remove selected mod"""
        if not self.current_manager:
            return
        
        selection = self.mods_tree.selection()
        if not selection:
            messagebox.showwarning("Warning", "Please select a mod to remove.")
            return

        mod_name = self.mods_tree.item(selection[0])["text"]
        if messagebox.askyesno("Confirm", f"Remove mod '{mod_name}'?"):
            if self.current_manager.remove_mod(mod_name):
                messagebox.showinfo("Success", "Mod removed!")
                self.refresh_mods_list()
            else:
                messagebox.showerror("Error", "Failed to remove mod.")

    def toggle_mod(self, event):
        """Toggle mod enabled/disabled on double-click"""
        if not self.current_manager:
            return
        
        selection = self.mods_tree.selection()
        if not selection:
            return

        mod_name = self.mods_tree.item(selection[0])["text"]
        mod_info = self.current_manager.mods["installed_mods"].get(mod_name)
        
        if mod_info:
            if mod_info["enabled"]:
                self.current_manager.disable_mod(mod_name)
            else:
                self.current_manager.enable_mod(mod_name)
            self.refresh_mods_list()
            self.update_game_info("Current Game", self.current_game_path)

    def refresh_mods_list(self):
        """Refresh the mods tree"""
        for item in self.mods_tree.get_children():
            self.mods_tree.delete(item)

        if not self.current_manager:
            return

        for mod_name, enabled in self.current_manager.list_mods():
            status = "✓ Enabled" if enabled else "Disabled"
            self.mods_tree.insert("", "end", text=mod_name, values=(status,))


def main():
    root = tk.Tk()
    app = ModManagerGUI(root)
    root.mainloop()


if __name__ == "__main__":
    main()
