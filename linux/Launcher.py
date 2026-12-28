#!/usr/bin/env python3
"""Classique + Chaos — frontend for the bundled Linux launcher."""
import json
from pathlib import Path
import queue
import subprocess
import threading

try:
    import tkinter as tk
    from tkinter import ttk, filedialog, messagebox
except ImportError:
    raise SystemExit("Installez python3-tk avec sudo apt install python3-tk ou utilisez ./Online")

ROOT = Path(__file__).resolve().parent
ENGINE = [str(ROOT / "Online")]
PROFILE = ROOT / "Jeu" / "profile"
SIZES = ["1280 × 960", "640 × 480", "960 × 720", "1280 × 720", "1600 × 900", "1920 × 1080", "1280 × 800", "2560 × 1440", "3840 × 2160"]
GAMES = {"Menus et plateaux": 0,
         "Manta Rings": 401,
         "Slime Time": 402,
         "Booksquirm": 403,
         "Trace Race": 404,
         "Mario Medley": 405,
         "Avalanche!": 406,
         "Domination": 407,
         "Paratrooper Plunge": 408,
         "Toad's Quick Draw": 409,
         "Three Throw": 410,
         "Photo Finish": 411,
         "Mr. Blizzard's Brigade": 412,
         "Bob-omb Breakers": 413,
         "Long Claw of the Law": 414,
         "Stamp Out!": 415,
         "Candlelight Flight": 416,
         "Makin' Waves": 417,
         "Hide and Go BOOM!": 418,
         "Tree Stomp": 419,
         "Fish n' Drips": 420,
         "Hop or Pop": 421,
         "Money Belts": 422,
         "GOOOOOOOAL!!": 423,
         "Blame It on the Crane": 424,
         "The Great Deflate": 425,
         "Revers-a-Bomb": 426,
         "Right Oar Left?": 427,
         "Cliffhangers": 428,
         "Team Treasure Trek": 429,
         "Pair-a-sailing": 430,
         "Order Up": 431,
         "Dungeon Duos": 432,
         "Beach Volley Folly": 433,
         "Cheep Cheep Sweep": 434,
         "Darts of Doom": 435,
         "Fruits of Doom": 436,
         "Balloon of Doom": 437,
         "Chain Chomp Fever": 438,
         "Paths of Peril": 439,
         "Bowser's Bigger Blast": 440,
         "Butterfly Blitz": 441,
         "Barrel Baron": 442,
         "Mario Speedwagons": 443,
        }
BG, INK, SOFT, BLUE = "#f3f6fb", "#182d4b", "#435b77", "#1556c5"


class Launcher:
    def __init__(self, root):
        self.root, self.proc, self.events = root, None, queue.Queue(maxsize=256)
        root.title("Classique + Chaos   ·   Linux")
        root.configure(bg=BG)
        root.protocol("WM_DELETE_WINDOW", self.close)
        root.option_add("*Font", "TkDefaultFont")
        style = ttk.Style(root)
        style.theme_use("clam")
        style.configure(".", font="TkDefaultFont", foreground=INK, background=BG)
        style.configure("TNotebook", borderwidth=0)
        style.configure("TNotebook.Tab", padding=(18, 7))
        style.map("TNotebook.Tab", background=[("selected", "white")], foreground=[("selected", BLUE)])
        style.configure("TButton", padding=(10, 6), borderwidth=1)
        style.configure("Primary.TButton", foreground="white", background=BLUE, padding=(18, 9))
        style.map("Primary.TButton", background=[("disabled", SOFT), ("active", "#0c439e")])
        style.configure("TEntry", padding=5, fieldbackground="white")
        style.configure("TCombobox", padding=4, arrowsize=14)
        style.map("TCombobox", fieldbackground=[("readonly", "white")])
        style.configure("Note.TLabel", foreground=SOFT)
        style.configure("Section.TLabel", foreground=BLUE, font="TkHeadingFont")
        head = tk.Frame(root, bg=INK, padx=18, pady=10)
        head.pack(fill="x")
        tk.Label(head, text="Mario Party 4", font=("DejaVu Sans", 14, "bold"),
                 bg=INK, fg="white").pack(side="left")
        self.network = tk.Label(head, bg=INK, fg="#a6efdb")
        self.network.pack(side="right")
        footer = ttk.Frame(root, padding=(16, 8))
        footer.pack(side="bottom", fill="x")
        self.status = tk.StringVar(value="Choisissez votre mode de jeu.")
        self.run = ttk.Button(footer, text="Jouer", style="Primary.TButton", command=self.start)
        self.run.pack(side="right", padx=(8, 0))
        self.stop = ttk.Button(footer, text="Annuler", state="disabled", command=self.cancel)
        self.stop.pack(side="right")
        note = ttk.Label(footer, textvariable=self.status, wraplength=415, style="Note.TLabel")
        note.pack(side="left", fill="x", expand=True)
        note.bind("<Configure>", lambda e: note.configure(wraplength=max(80, e.width - 6)))
        # Scroll both ways on small desktops and with enlarged system fonts.
        surface = ttk.Frame(root)
        surface.pack(fill="both", expand=True)
        surface.columnconfigure(0, weight=1)
        surface.rowconfigure(0, weight=1)
        canvas = tk.Canvas(surface, bg=BG, highlightthickness=0)
        canvas.grid(row=0, column=0, sticky="nsew")
        for axis, pos in (("x", (1, 0, "ew")), ("y", (0, 1, "ns"))):
            scroll = ttk.Scrollbar(surface, orient="horizontal" if axis == "x" else "vertical",
                                   command=getattr(canvas, axis + "view"))
            scroll.grid(row=pos[0], column=pos[1], sticky=pos[2])
            def update(first, last, bar=scroll):
                bar.set(first, last)
                if float(first) <= 0 and float(last) >= 1:
                    bar.grid_remove()
                else:
                    bar.grid()
            canvas.configure(**{axis + "scrollcommand": update})
        self.tabs = ttk.Notebook(canvas)
        window = canvas.create_window(0, 0, window=self.tabs, anchor="nw")
        def resize(_):
            canvas.itemconfigure(window, width=max(canvas.winfo_width(), self.tabs.winfo_reqwidth()))
            canvas.configure(scrollregion=canvas.bbox("all"))
        canvas.bind("<Configure>", resize)
        self.tabs.bind("<Configure>", resize)
        for text in ("Jouer", "Réglages"):
            tab = ttk.Frame(self.tabs, padding=(18, 12))
            self.tabs.add(tab, text=text)
            if text == "Jouer":
                self.play = tab
            else:
                self.settings = tab
        self.draw_play()
        self.draw_settings()
        self.mode_changed()
        self.reload()
        root.geometry(f"{min(740, root.winfo_screenwidth()-28)}x{min(612, root.winfo_screenheight()-90)}")
        root.after(100, self.poll)

    def combo(self, parent, values, row, col, width=15, span=1):
        field = ttk.Combobox(parent, values=list(values), state="readonly", width=width)
        field.current(0)
        field.grid(row=row, column=col, columnspan=span, padx=4, pady=4, sticky="ew")
        return field

    def draw_play(self):
        p = self.play
        p.columnconfigure(0, weight=1)
        ttk.Label(p, text="Disque personnel   ·   USA Rev. 0", style="Section.TLabel").grid(row=0, column=0, sticky="w")
        self.disc = tk.StringVar()
        self.path = ttk.Entry(p, textvariable=self.disc)
        self.path.grid(row=1, column=0, sticky="ew", pady=6)
        ttk.Button(p, text="Parcourir…", command=self.browse).grid(row=1, column=1, padx=(8, 0))
        modes = ttk.Frame(p)
        modes.grid(row=2, column=0, columnspan=2, sticky="ew", pady=6)
        self.mode = tk.StringVar(value="local")
        for value, label in (("local", "Local"), ("join", "Rejoindre"), ("host", "Héberger")):
            ttk.Radiobutton(modes, text=label, variable=self.mode, value=value,
                            command=self.mode_changed).pack(side="left", padx=(0, 22))
        self.preset_mode = ttk.Combobox(modes, values=("Classique", "Chaos", "Personnalisé"), width=15, state="readonly")
        self.preset_mode.current(0)
        self.preset_mode.pack(side="left")
        self.rule_button = ttk.Button(modes, text="Règles…", command=self.edit_rules)
        self.rule_button.pack(side="left", padx=6)
        self.local = ttk.Frame(p)
        self.local.grid(row=3, column=0, columnspan=2, sticky="ew", pady=10)
        ttk.Label(self.local, text="Quel affichage pour ce PC ?", style="Section.TLabel").pack(anchor="w")
        ttk.Label(self.local, text="Sur un petit portable, commencez en 640 × 480 avec le compteur FPS.",
                  wraplength=500, style="Note.TLabel").pack(anchor="w", pady=8)
        ttk.Button(self.local, text="Choisir le profil Toshiba", command=lambda: self.preset(1)).pack(anchor="w")
        self.online = n = ttk.Frame(p)
        n.grid(row=3, column=0, columnspan=2, sticky="ew")
        n.columnconfigure(1, weight=1)
        ttk.Label(n, text="Pseudo").grid(row=0, column=0, sticky="w")
        self.nick = ttk.Entry(n, width=16)
        self.nick.insert(0, "Joueur")
        self.nick.grid(row=0, column=1, sticky="ew", padx=8)
        ttk.Label(n, text="Joueurs locaux").grid(row=0, column=2)
        self.seats = self.combo(n, range(1, 4), 0, 3, 3)
        self.host = h = ttk.Frame(n)
        h.grid(row=1, column=0, columnspan=4, sticky="ew")
        h.columnconfigure(1, weight=1)
        h.columnconfigure(3, weight=1)
        for row, col, title in [(0, 0, "IPv4 à partager"), (0, 2, "Port UDP"), (1, 0, "PC au total"),
                                (1, 2, "Délai (images)"), (2, 0, "Partie"), (3, 0, "Reprise")]:
            ttk.Label(h, text=title).grid(row=row, column=col, sticky="w", padx=(0, 6))
        self.ip, self.port = ttk.Entry(h, width=16), ttk.Entry(h, width=7)
        self.ip.grid(row=0, column=1, sticky="ew", padx=4)
        self.port.grid(row=0, column=3, sticky="ew", padx=4)
        self.port.insert(0, "51904")
        self.pcs = self.combo(h, range(2, 5), 1, 1, 4)
        self.delay = self.combo(h, range(11), 1, 3, 4)
        self.delay.current(4)
        self.game = self.combo(h, GAMES, 2, 1, 20, 3)
        self.resume = self.combo(h, ["Nouvelle partie"], 3, 1, 24, 3)
        self.resume.bind("<<ComboboxSelected>>", self.lock_rules)
        self.game.bind("<<ComboboxSelected>>", self.game_changed)
        ttk.Label(n, text="Invitation privée", style="Section.TLabel").grid(row=2, column=0, columnspan=2, sticky="w", pady=4)
        self.code = tk.Text(n, width=42, height=4, wrap="char", font="TkFixedFont",
                            relief="solid", borderwidth=1, padx=6, pady=5, undo=False)
        self.code.grid(row=3, column=0, columnspan=3, sticky="ew")
        self.clip = ttk.Button(n, text="Coller", command=self.clipboard)
        self.clip.grid(row=3, column=3, padx=6)

    def draw_settings(self):
        p = self.settings
        p.columnconfigure(1, weight=1)
        p.columnconfigure(3, weight=1)
        bar = ttk.Frame(p)
        bar.grid(row=0, column=0, columnspan=4, sticky="ew", pady=(0, 10))
        for index, name in [(1, "Toshiba · 480p"), (2, "Équilibré · 720p")]:
            ttk.Button(bar, text=name, command=lambda i=index:self.preset(i)).pack(side="left", padx=3)
        ttk.Button(bar, text="Restaurer la vidéo", command=self.restore).pack(side="right")
        ttk.Label(p, text="Affichage", style="Section.TLabel").grid(row=1, column=0, sticky="w")
        for r, c, title in [(1, 2, "Format"), (2, 0, "Fenêtre"), (2, 2, "Rendu interne"), (3, 0, "Ombres"), (3, 2, "Cache en ligne")]:
            ttk.Label(p, text=title).grid(row=r, column=c, sticky="w", padx=4)
        self.aspect = self.combo(p, ["Auto", "Original 4:3", "Forcer (local)", "Étiré (ancien)"], 1, 3, 14)
        self.size = self.combo(p, SIZES, 2, 1, 14)
        self.scale = self.combo(p, ["Auto"]+[f"{v}×" for v in range(1, 13)], 2, 3, 9)
        self.shadows = self.combo(p, [f"{v}×" for v in range(1, 9)], 3, 1, 9)
        self.cache = self.combo(p, ["Auto", "16 Mio", "128 Mio"], 3, 3, 9)
        self.flags = {}
        for i, (key, title) in enumerate([("video.enableFullscreen", "Plein écran"), ("video.msaa4x", "MSAA 4× (au redémarrage)"),
                                          ("video.enableVsync", "Synchronisation verticale"), ("game.enableFpsOverlay", "Afficher les FPS")]):
            var = self.flags[key] = tk.BooleanVar()
            ttk.Checkbutton(p, text=title, variable=var).grid(row=4+i//2, column=2*(i%2), columnspan=2, sticky="w", pady=5)
        ttk.Label(p, text="Son", style="Section.TLabel").grid(row=6, column=0, sticky="w", pady=(12, 0))
        ttk.Label(p, text="Volume général").grid(row=7, column=0, sticky="w")
        self.volume = tk.IntVar()
        tk.Scale(p, from_=0, to=100, resolution=1, orient="horizontal", variable=self.volume,
                 bg=BG, fg=INK, highlightthickness=0, troughcolor="#dce4ef").grid(row=7, column=1, columnspan=3, sticky="ew")
        self.hint = ttk.Label(p, wraplength=530, style="Note.TLabel")
        self.hint.grid(row=8, column=0, columnspan=4, sticky="w", pady=10)
        ttk.Button(p, text="Enregistrer", command=lambda:self.start("save")).grid(row=9, column=0, columnspan=4, sticky="e")

    def reload(self):
        try:
            path = PROFILE / "config.json"
            cfg = json.loads(path.read_text(encoding="utf-8-sig")) if path.exists() else {}
            self.disc.set(cfg.get("backend.isoPath", ""))
            self.path.xview_moveto(1)
            mode = cfg.get("video.wideMode", 1 if "video.lockAspectRatio" in cfg else 0)
            if mode not in (0, 1, 2):
                mode = 1
            self.aspect.current(mode if cfg.get("video.lockAspectRatio", True) else 3)
            self.size.current(cfg.get("video.windowPreset", 0))
            self.scale.current(cfg.get("game.internalResolutionScale", 0))
            self.shadows.current(cfg.get("game.shadowResolutionMultiplier", 1)-1)
            self.volume.set(cfg.get("audio.masterVolume", 80))
            for key, var in self.flags.items():
                var.set(cfg.get(key, key == "video.enableVsync"))
            info = subprocess.run(ENGINE+["--info"], cwd=ROOT, capture_output=True, text=True, timeout=10)
            if info.returncode:
                raise ValueError(info.stderr or "Vérifiez Online.dll")
            state = json.loads(info.stdout)
            self.labels = state["Labels"]
            if not hasattr(self, "custom"):
                last = state["Last"]
                self.custom = last if last.startswith("P") else "PFFFFFF"
                self.preset_mode.current(0 if last=="C" else 1 if last=="H" else 2)
            self.network.configure(text="●  QUIC disponible" if state["Quic"] else "QUIC indisponible")
            self.turns = {"Nouvelle partie": ""}
            self.turns.update({t["Label"]:t["Key"] for t in state["Turns"]})
            self.resume.configure(values=list(self.turns))
            if self.resume.get() not in self.turns:
                self.resume.current(0)
            self.lock_rules()
            self.auto = state["Compact"]
            self.run.configure(state="normal")
            self.hint.configure(text=f"Cache automatique : {16 if self.auto else 128} Mio. En cas de saccades avec 16 Mio, essayez 128 Mio. Le choix du cache vaut pour cette ouverture du lanceur.")
        except (OSError, ValueError, tk.TclError, subprocess.SubprocessError) as err:
            self.run.configure(state="disabled")
            self.status.set("Chargement impossible. " + str(err))

    def lock_rules(self, *_):
        saved = self.mode.get()=="host" and self.resume.current()>0
        self.preset_mode.configure(state="disabled" if saved or self.mode.get()=="join" else "readonly")
        self.rule_button.configure(state="disabled" if self.mode.get()=="join" else "normal")

    def selection(self):
        if self.mode.get()=="host" and self.resume.current()>0:
            return self.turns[self.resume.get()].split("-")[0]
        return ("C", "H", self.custom)[self.preset_mode.current()]

    def bits(self, rule):
        if rule in ("C", "H"):
            return 0 if rule=="C" else 0xffffff
        if len(rule)!=7 or rule[0]!="P" or any(c not in "0123456789ABCDEF" for c in rule[1:]):
            raise ValueError("Invitation invalide")
        return int(rule[1:], 16)

    def edit_rules(self):
        rule = self.selection()
        bits = self.bits(rule)
        editable = rule.startswith("P") and str(self.preset_mode.cget("state"))=="readonly"
        win = tk.Toplevel(self.play)
        win.title("Règles de la partie")
        win.transient(self.play.winfo_toplevel())
        win.grab_set()
        ttk.Label(win, text="Case cochée = règle Chaos. Les autres restent classiques.", padding=10).pack()
        tabs = ttk.Notebook(win)
        tabs.pack(fill="both", expand=True)
        flags = []
        for i, label in enumerate(self.labels):
            if i%12==0:
                panel = ttk.Frame(tabs, padding=12)
                tabs.add(panel, text=f"Règles {i+1} à {i+12}")
            value = tk.BooleanVar(value=bool(bits & (1<<i)))
            flags.append(value)
            ttk.Checkbutton(panel, text=label, variable=value, state="normal" if editable else "disabled").pack(anchor="w", pady=2)
        def apply():
            if editable:
                self.custom = "P%06X" % sum(1<<i for i,v in enumerate(flags) if v.get())
            win.destroy()
        ttk.Button(win, text="Appliquer" if editable else "Fermer", command=apply).pack(pady=8)

    def mode_changed(self):
        self.lock_rules()
        mode = self.mode.get()
        self.run.configure(text={"local":"Jouer", "host":"Créer le salon", "join":"Rejoindre"}[mode])
        self.local.grid_remove()
        self.online.grid_remove()
        self.host.grid_remove()
        self.code.configure(state="normal")
        self.code.delete("1.0", "end")
        if mode == "local":
            self.local.grid()
        else:
            self.online.grid()
            self.clip.configure(text="Copier" if mode == "host" else "Coller")
            if mode == "host":
                self.host.grid()
                self.code.configure(state="disabled")
        self.status.set("Utilisez une IPv4 accessible et le port UDP indiqué." if mode=="host" else "Les réglages seront appliqués au démarrage.")

    def game_changed(self, _):
        self.resume.current(0)
        self.resume.configure(state="disabled" if self.game.current() else "readonly")
        self.lock_rules()

    def browse(self):
        path = filedialog.askopenfilename(title="Disque USA Rev. 0", filetypes=[("GameCube", "*.iso *.ciso *.ISO *.CISO"), ("Tous", "*")])
        if path:
            self.disc.set(path)
            self.path.xview_moveto(1)

    def clipboard(self):
        if self.mode.get()=="host":
            code = self.code.get("1.0", "end-1c")
            if code:
                self.root.clipboard_clear()
                self.root.clipboard_append(code)
                self.status.set("Invitation copiée. Partagez-la en privé.")
        else:
            try:
                code = self.root.clipboard_get()
            except tk.TclError:
                self.status.set("Le presse-papiers ne contient pas de texte.")
                return
            self.code.delete("1.0", "end")
            self.code.insert("1.0", code.strip())

    def preset(self, index):
        self.tabs.select(self.settings)
        self.size.current(index)
        self.scale.current(1)
        self.shadows.current(0)
        self.flags["video.enableFullscreen"].set(False)
        self.aspect.current(1)
        self.flags["video.msaa4x"].set(False)
        self.flags["game.enableFpsOverlay"].set(True)
        self.cache.current(0)
        self.status.set("Profil sélectionné. Cliquez sur Enregistrer ou lancez la partie.")

    def restore(self):
        if self.proc:
            return
        try:
            r = subprocess.run(ENGINE+["--restore-video"], cwd=ROOT, capture_output=True, text=True, timeout=10)
            self.status.set((r.stderr or r.stdout).strip())
            if r.returncode==0:
                self.reload()
        except (OSError, subprocess.SubprocessError) as err:
            self.status.set(str(err))

    def request(self, mode):
        settings = {k:v.get() for k,v in self.flags.items()}
        aspect = self.aspect.current()
        settings["video.lockAspectRatio"] = aspect != 3
        settings["video.wideMode"] = 1 if aspect == 3 else aspect
        settings.update({"video.windowPreset":self.size.current(), "game.internalResolutionScale":self.scale.current(),
                         "game.shadowResolutionMultiplier":self.shadows.current()+1, "audio.masterVolume":self.volume.get()})
        data = dict(Mode=mode, Rules=self.selection(), Settings=settings, Disc=self.disc.get().strip())
        if mode in ("host", "join"):
            data.update(Nick=self.nick.get().strip(), Seats=int(self.seats.get()),
                        Compact=[self.auto, True, False][self.cache.current()])
        if mode == "host":
            data.update(Address=self.ip.get().strip(), Port=int(self.port.get()), Computers=int(self.pcs.get()),
                        Game=GAMES[self.game.get()], Delay=int(self.delay.get()), Resume=self.turns[self.resume.get()])
        if mode == "join":
            data["Invite"]="".join(self.code.get("1.0", "end").split())
        return data

    def start(self, mode=None):
        if self.proc:
            return
        mode = mode or self.mode.get()
        try:
            data = self.request(mode)
            if mode=="join":
                fields=data["Invite"].split("|")
                if len(fields)!=7 or fields[0]!="mp4-online5-room8":
                    raise ValueError("Invitation invalide ou ancienne version.")
                rule=fields[-1]
                bits=self.bits(rule)
                title={"C":"Classique","H":"Chaos"}.get(rule,"Personnalisé")
                desc="\n".join(label for i,label in enumerate(self.labels) if bits & (1<<i))
                if not messagebox.askokcancel("Rejoindre avec ces règles ?",title+"\n"+desc):
                    return
            if not data["Disc"] and mode != "save":
                self.tabs.select(self.play)
                self.browse()
                if not self.disc.get():
                    return
                data["Disc"]=self.disc.get()
            proc = subprocess.Popen(ENGINE+["--gui"], cwd=ROOT, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                    stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
        except (OSError, ValueError, AttributeError) as err:
            self.status.set(str(err))
            return
        self.proc, self.active = proc, mode
        self.run.configure(state="disabled")
        self.status.set("Enregistrement…" if mode=="save" else "Démarrage…")
        self.frozen=[]
        def freeze(parent):
            for widget in parent.winfo_children():
                if widget != self.clip and isinstance(widget, (ttk.Button, ttk.Radiobutton, ttk.Combobox, ttk.Checkbutton, ttk.Entry, tk.Scale, tk.Text)):
                    self.frozen.append((widget, widget.cget("state")))
                    widget.configure(state="disabled")
                freeze(widget)
        freeze(self.tabs)
        if mode in ("host","join"):
            self.tabs.select(self.play)
            self.stop.configure(state="normal")
        if mode=="join":
            self.clip.configure(state="disabled")
        def read():
            try:
                proc.stdin.write(json.dumps(data)+"\n")
                proc.stdin.flush()
            except BrokenPipeError:
                pass
            with proc.stdout:
                for line in proc.stdout:
                    if line.strip():
                        # Bound memory even if a driver prints many lines per frame.
                        if self.events.full() and not line.startswith("INVITE "):
                            continue
                        self.events.put(line.strip())
            result = proc.wait()
            proc.stdin.close()
            self.events.put(result)
        threading.Thread(target=read, daemon=True).start()

    def poll(self):
        for _ in range(80):
            try:
                item = self.events.get_nowait()
            except queue.Empty:
                break
            if isinstance(item, int):
                self.proc = None
                for widget, state in self.frozen:
                    widget.configure(state=state)
                self.run.configure(state="normal")
                self.stop.configure(state="disabled")
                self.clip.configure(state="normal")
                if self.active=="host":
                    self.code.configure(state="normal")
                    self.code.delete("1.0", "end")
                    self.code.configure(state="disabled")
                if item==0:
                    self.status.set("Réglages enregistrés." if self.active=="save" else "Partie terminée.")
                    self.reload()
                elif self.status.get() in ("Enregistrement…", "Démarrage…"):
                    self.status.set("Le lanceur s’est arrêté. Vérifiez le disque et les bibliothèques Linux.")
            elif item.startswith("INVITE "):
                self.code.configure(state="normal")
                self.code.delete("1.0", "end")
                self.code.insert("1.0", item[7:])
                self.code.configure(state="disabled")
            elif "mp4-online5-" not in item:
                if "· lancement" in item:
                    self.stop.configure(state="disabled")
                self.status.set(item[:150])
        self.root.after(100, self.poll)

    def cancel(self):
        if self.proc and self.active in ("host","join"):
            try:
                self.proc.stdin.write("cancel\n")
                self.proc.stdin.flush()
            except (OSError, ValueError):
                return
            self.stop.configure(state="disabled")
            self.status.set("Fermeture du salon…")

    def close(self):
        if self.proc:
            self.status.set("Fermez le jeu ou annulez le salon avant de quitter.")
        else:
            self.root.destroy()


if __name__=="__main__":
    root = tk.Tk()
    Launcher(root)
    root.mainloop()
