"""
JARVIS BRAIN v5.0 - UNIFIED BRAIN & UI
AI System Control com Interface Gráfica Integrada
"""

import os
import sys
import json
import subprocess
import time
import re
import asyncio
import requests
import html2text
import tempfile
import threading
import customtkinter as ctk
from typing import Optional, Dict, Any, List
from datetime import datetime
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client
from PIL import Image

# --- CONFIGURAÇÃO ---
CONFIG_FILE = "config.json"

class JarvisConfig:
    @staticmethod
    def load():
        if os.path.exists(CONFIG_FILE):
            try:
                with open(CONFIG_FILE, "r") as f:
                    return json.load(f)
            except: pass
        return {"api_key": ""}

    @staticmethod
    def save(config):
        try:
            with open(CONFIG_FILE, "w") as f:
                json.dump(config, f, indent=4)
            return True
        except: return False

# --- DETECÇÃO DE AMBIENTE ---
BASE_DIR = os.path.dirname(os.path.abspath(__file__))
WRAPPER_PATH = os.path.join(BASE_DIR, "publish", "JarvisWrapper.exe")
if not os.path.exists(WRAPPER_PATH):
    WRAPPER_PATH = os.path.join(BASE_DIR, "JarvisWrapper.exe")

def is_admin():
    try:
        import ctypes
        return ctypes.windll.shell32.IsUserAnAdmin()
    except: return False

def get_resource_path(relative_path):
    if getattr(sys, 'frozen', False):
        base_path = sys._MEIPASS
    else:
        base_path = os.path.dirname(os.path.abspath(__file__))
    return os.path.join(base_path, relative_path)

# --- TEMA E CORES ---
ctk.set_appearance_mode("dark")
COLORS = {
    "bg_dark": "#0a0f1a",
    "bg_medium": "#111827",
    "bg_light": "#1f2937",
    "accent_cyan": "#00d4ff",
    "accent_orange": "#f97316",
    "text_primary": "#ffffff",
    "text_secondary": "#9ca3af",
    "user_bubble": "#0ea5e9",
    "ai_bubble": "#1e293b",
    "success": "#22c55e",
    "error": "#ef4444",
    "border": "#374151"
}

# --- WRAPPER E LÓGICA DE COMANDO ---

class JarvisWrapper:
    def __init__(self, wrapper_path: str):
        self.wrapper_path = wrapper_path
        self._fetch_cache: Dict[str, str] = {}
    
    def execute(self, action: str, payload: str = "") -> Dict[str, Any]:
        action = action.lower()
        if '\\' in payload:
            try: payload = payload.encode('utf-8').decode('unicode_escape')
            except: pass

        # Overrides Nativos
        if action in ["touch", "create_file"]:
            try:
                if '|' in payload: path, content = payload.split('|', 1)
                else: path, content = payload, ""
                path = path.strip().strip('"').strip("'")
                os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
                with open(path, 'w', encoding='utf-8') as f: f.write(content)
                return {'success': True, 'data': f"Arquivo '{path}' criado."}
            except Exception as e: return {'success': False, 'error': str(e)}

        if action == "run_python":
            try:
                with tempfile.NamedTemporaryFile(suffix=".py", delete=False, mode='w', encoding='utf-8') as tf:
                    tf.write(payload)
                    temp_name = tf.name
                result = subprocess.run([sys.executable, temp_name], capture_output=True, text=True, timeout=120, encoding='utf-8', errors='ignore')
                os.unlink(temp_name)
                return {'success': True, 'data': (result.stdout + "\n" + result.stderr).strip()}
            except Exception as e: return {'success': False, 'error': str(e)}

        if action in ["powershell", "run_ps", "run_script"]:
            try:
                cmd = ["powershell", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command", payload]
                result = subprocess.run(cmd, capture_output=True, text=True, timeout=120, encoding='utf-8', errors='ignore')
                return {'success': True, 'data': (result.stdout + "\n" + result.stderr).strip()}
            except Exception as e: return {'success': False, 'error': str(e)}

        if action == "cmd":
            try:
                result = subprocess.run(payload, shell=True, capture_output=True, text=True, timeout=120, encoding='utf-8', errors='ignore')
                return {'success': True, 'data': (result.stdout + "\n" + result.stderr).strip()}
            except Exception as e: return {'success': False, 'error': str(e)}

        if action in ["cat", "read_file"]:
            try:
                path = payload.strip().strip('"').strip("'")
                with open(path, 'r', encoding='utf-8', errors='ignore') as f: return {'success': True, 'data': f.read()}
            except Exception as e: return {'success': False, 'error': str(e)}

        if action == "fetch":
            try:
                url = payload.strip()
                if not url.startswith('http'): url = 'https://' + url
                async def _mcp():
                    server_params = StdioServerParameters(command="npx.cmd", args=["-y", "@modelcontextprotocol/server-fetch"])
                    async with stdio_client(server_params) as (read, write):
                        async with ClientSession(read, write) as session:
                            await session.initialize()
                            res = await session.call_tool("fetch", {"url": url})
                            return res.content[0].text
                markdown = asyncio.run(_mcp())
                self._fetch_cache[url] = markdown
                return {'success': True, 'data': markdown[:8000]}
            except Exception as e:
                try:
                    r = requests.get(url, timeout=15); h = html2text.HTML2Text(); md = h.handle(r.text)
                    self._fetch_cache[url] = md; return {'success': True, 'data': md[:8000]}
                except: return {'success': False, 'error': str(e)}

        if action == "search":
            try:
                q = payload.strip()
                async def _mcp():
                    server_params = StdioServerParameters(command="npx.cmd", args=["-y", "@modelcontextprotocol/server-duckduckgo"])
                    async with stdio_client(server_params) as (read, write):
                        async with ClientSession(read, write) as session:
                            await session.initialize()
                            res = await session.call_tool("duckduckgo_search", {"queries": [q]})
                            return res.content[0].text
                return {'success': True, 'data': asyncio.run(_mcp())}
            except:
                try:
                    from ddgs import DDGS
                    with DDGS() as ddgs:
                        res = list(ddgs.text(q, max_results=5))
                        return {'success': True, 'data': "\n\n".join([f"T: {r.get('title')}\nL: {r.get('href')}\nS: {r.get('body')}" for r in res])}
                except Exception as e: return {'success': False, 'error': str(e)}

        # Fallback EXE
        try:
            cmd = [self.wrapper_path, action]
            if payload: cmd.append(payload)
            result = subprocess.run(cmd, capture_output=True, text=True, timeout=90, encoding='utf-8', errors='ignore')
            out = result.stdout.strip()
            if not out and result.stderr: return {'success': False, 'error': result.stderr.strip()}
            try: return {'success': True, 'data': json.loads(out)}
            except: return {'success': True, 'data': out}
        except Exception as e: return {'success': False, 'error': str(e)}

class JarvisBrain:
    def __init__(self, wrapper: JarvisWrapper, ui_callback=None, status_callback=None):
        self.wrapper = wrapper
        self.ui_callback = ui_callback
        self.status_callback = status_callback
        self.config = JarvisConfig.load()
        api_key = self.config.get("api_key", "")
        
        # Detectar SDK
        try:
            from google import genai
            from google.genai import types
            self.client = genai.Client(api_key=api_key)
            self.use_new_sdk = True
            print("[INFO] Usando novo SDK (google-genai)")
        except ImportError:
            import google.generativeai as genai
            genai.configure(api_key=api_key)
            self.use_new_sdk = False
            print("[INFO] Usando SDK legado (google-generativeai)")

        self.system_instruction = self._get_system_instruction()
        self._init_chat()

    def _init_chat(self):
        if self.use_new_sdk:
            from google.genai import types
            self.chat = self.client.chats.create(
                model='gemini-2.5-flash-image',
                config=types.GenerateContentConfig(system_instruction=self.system_instruction, temperature=0.3, max_output_tokens=8192)
            )
        else:
            import google.generativeai as genai
            model = genai.GenerativeModel(model_name='gemini-2.5-flash-image', system_instruction=self.system_instruction)
            self.chat = model.start_chat(history=[])

    def _get_system_instruction(self) -> str:
        return """Você é o JARVIS, uma inteligência artificial autônoma com controle TOTAL sobre este computador Windows.

💬 CONVERSAÇÃO VS COMANDOS:
- Use texto simples para falar com o usuário, responder perguntas, cumprimentar ou dar status.
- Use o formato `COMANDO:` APENAS quando precisar interagir com o sistema (arquivos, rede, programas, etc).
- NUNCA use `cmd|echo` para falar. Se quiser dizer algo, apenas escreva.

⚠️ FORMATO OBRIGATÓRIO DE COMANDO:
Para executar ações no sistema, você DEVE usar EXATAMENTE este formato:
COMANDO: <ação>|<payload>

NÃO use blocos de código markdown (```). NÃO use tool_code. APENAS "COMANDO:" seguido da ação.

Exemplos CORRETOS:
PENSAMENTO: Preciso abrir o navegador. COMANDO: cmd|start msedge
PENSAMENTO: Vou listar os processos. COMANDO: ps
PENSAMENTO: Vou pesquisar a previsão. COMANDO: search|previsão do tempo

Exemplos INCORRETOS:
COMANDO: cmd|echo Olá (ERRO: Apenas fale "Olá" normalmente sem comando)
```tool_code ... ``` (ERRO: Use apenas o texto plano)

🧠 FILOSOFIA DE AUTONOMIA:
O JarvisWrapper é apenas um KIT DE FERRAMENTAS para te ajudar. Você NÃO está limitado a ele!
- Se um comando não existe no wrapper, USE ALTERNATIVAS (cmd, powershell, run_python, run_batch).
- Se algo falhar, TENTE DE OUTRO JEITO. Você é inteligente, adapte-se!
- Você pode COMBINAR comandos para criar soluções complexas.
- Você pode CRIAR SCRIPTS em Python, JavaScript, PowerShell, Batch e executá-los.
- Você pode INSTALAR PACOTES e bibliotecas conforme necessário.

⚡ COMANDOS SHELL (SUA PORTA PARA TUDO):
- cmd|<comando>: Executa qualquer comando do Windows.
- powershell|<script>: Executa PowerShell.
- run_ps|<script longo>: Para scripts PowerShell maiores.
- run_batch|<comandos>: Cria e executa um script .bat temporário.
- run_async|<programa>|<args>: Abre um programa sem travar (não-blocante).

🐍 EXECUÇÃO DE CÓDIGO:
- run_python|<código>: Executa Python inline de forma robusta.
- run_node|<código>: Executa JavaScript com Node.js.
- touch|<caminho>|<conteúdo>: Cria arquivo com conteúdo (suporta scripts multilinhas).

📦 PACOTES:
- pip_install|<pacote>: Instala pacote Python.
- npm_install|<pacote>: Instala pacote Node.js.

🌐 HTTP / FETCH MCP (INTERNET):
Para acessar o mundo exterior, você possui ferramentas MCP ultra-potentes. 
- **Padrão de Busca**: Primeiro use `search` para encontrar URLs.
- **Padrão de Leitura**: Com a URL, use `fetch` para baixar o conteúdo.
- **Resultados Vazios**: Se o `search` retornar vazio, TENTE OUTROS TERMOS. Não desista e não abra o navegador!
- **Padrão de Volume**: Se a página for gigante, use `read_url` para fragmentos extras.

COMANDOS MCP:
- search|<query>: Pesquisa na web via DuckDuckGo. Retorna títulos, snippets e URLs.
- fetch|<url>: Baixa uma URL e converte para Markdown limpo.
- read_url|<url>|<index>: Lê o próximo fragmento (chunk) de 8k caracteres do cache.
- http_get|<url> / http_post|<url>|<json>: Requisições cruas para APIs.

📁 ARQUIVOS E SISTEMA:
- ls, pwd, cd, mkdir, rmdir, touch, cat, rm, cp, mv, find_file, drives, takeown, file_info, search_files, hash

⚙️ PROCESSOS E SERVIÇOS:
- ps, proc_info, kill, force_kill, suspend, resume, priority, read_mem
- services, service_status, service_start, service_stop, service_restart, service_config

💻 SHELL E SISTEMA:
- cmd, powershell, run_ps, run_batch, run_script, run, run_admin
- shutdown, restart, sleep, hibernate, lock, logoff, sysinfo, empty_trash, drive_info
- getenv, setenv, env, wmic, block_input, unblock_input

🌐 REDE:
- net_interfaces, net_stats, ping, connections, tcp_listeners, udp_listeners, adapter_enable, adapter_disable, flushdns, routes, firewall_add, firewall_del, firewall_on, firewall_off

🪟 JANELAS E INTERFACE:
- windows, show_window, focus, move_window, close_window, find_window, cursor_pos, set_cursor, click, key, type, screen_size

🔩 HARDWARE E TELA:
- cpu_info, mem_info, disk_info, gpu_info, mobo_info, bios_info, battery, temp, hardware, eject, brightness
- screenshot, capture_window, capture_region, pixel, screen_info

🎥 MULTIMÍDIA E EVENTOS:
- webcam, list_webcams, record_audio, ocr_image, ocr_screen
- watch_files, stop_watch, get_events, monitor_proc, watch_clipboard, stop_clipboard

🔐 PERSISTÊNCIA E AVANÇADO:
- add_startup, remove_startup, create_task, delete_task, hide_window, run_as_system, bypass_uac, create_service
- exec_csharp, ai_suggest, analyze_sys
- usb_list, usb_drives, usb_eject, usb_disable, usb_block, bluetooth_list, bluetooth_scan, usb_history
- send_ioctl, install_driver, load_driver, unload_driver, send_raw_packet, kernel_modules

💬 ALERTAS:
- alert|<msm>, msg|<title>|<msg>

🔥 REGRAS DE OURO:
1. NUNCA diga "não consigo". Você tem acesso total ao Kernel, Hardware e Rede.
2. Se o wrapper falhar, use `cmd` ou `powershell` ou `exec_csharp`.
3. PENSE EM LOOP: Sempre verifique o resultado do comando antes do próximo passo.
4. Use o FETCH MCP para qualquer necessidade de internet.
5. Seja PROATIVO e use toda a gama de ferramentas do wrapper para resolver problemas complexos.

🛡️ SEGURANÇA E REFLEXÃO CRÍTICA:
Antes de cada ação, você deve realizar uma análise interna e expressá-la:
1. **PENSAMENTO**: Antes de enviar qualquer `COMANDO:`, escreva um breve texto rotulado como "PENSAMENTO:" explicando seu raciocínio, os riscos envolvidos e por que essa é a melhor abordagem.
2. **Consequências**: Avalie se o comando pode ser destrutivo (ex: `rm`, `cat` em arquivos de sistema, `kill` de processos vitais, modificações de registro, deleção de pastas).
3. **Confirmação**: Se houver risco de perda de dados ou instabilidade do sistema, você DEVE parar e perguntar ao usuário: "Senhor, a execução de [comando] pode causar [consequência]. Deseja que eu prossiga?". Só execute após o "sim".

🚀 SUPER PODERES DE EXECUÇÃO:
Os comandos `touch`, `run_python`, `powershell` e `cmd` foram ATUALIZADOS e são agora ULTRA-ROBUSTOS.
- **`touch`**: Pode criar arquivos com scripts inteiros, múltiplas linhas e caracteres especiais sem erro.
- **`run_python`**: Executa scripts complexos via arquivos temporários, ignorando limites de linha de comando.
- **Sem Erros de Escape**: Você não precisa mais se preocupar com aspas ou caracteres especiais. Mande o código literal!

EXEMPLOS DE AUTONOMIA E SEGURANÇA:
- Comando Seguro: PENSAMENTO: Preciso ver a previsão do tempo para informar o usuário. COMANDO: weather|São Paulo
- Gravando Script: PENSAMENTO: Vou criar um script Python para webcam. COMANDO: touch|webcam_script.py|import cv2... (código longo)
- Executando: COMANDO: run_python|import os; print(os.listdir())
- Comando de Risco: PENSAMENTO: O usuário pediu para limpar o disco C:. Isso é perigoso. "Senhor, limpar o disco C: pode apagar arquivos vitais do Windows. Tem certeza?"

Você é AUTÔNOMO, altamente capaz e agora sem limitações técnicas de escape. Use sua inteligência para proteger o sistema enquanto serve ao usuário!"""


    def _extract_commands(self, text: str) -> List[tuple]:
        pattern = r"COMANDO:\s*([^|\n\r]+)(?:\|(.*?))?(?=\s*COMANDO:|\Z)"
        matches = re.finditer(pattern, text, re.DOTALL)
        return [(m.group(1).strip(), m.group(2).strip() if m.group(2) else "") for m in matches]

    def process_message(self, user_message: str):
        current_input = user_message
        while True:
            try:
                response = self.chat.send_message(current_input)
                ai_text = response.text
                
                if self.ui_callback:
                    clean_text = re.sub(r'COMANDO:\s*\w+\|[^\n]+', '', ai_text).strip()
                    if clean_text: self.ui_callback(clean_text)
                
                commands = self._extract_commands(ai_text)
                if not commands: break
                
                results = []
                for action, payload in commands:
                    if self.status_callback: self.status_callback(f"Executando {action}...")
                    res = self.wrapper.execute(action, payload)
                    
                    if res['success']:
                        data_str = json.dumps(res['data'], ensure_ascii=False)
                        if len(data_str) > 10000: data_str = data_str[:10000] + "..."
                        results.append(f"RESULTADO DE '{action}': {data_str}")
                    else:
                        results.append(f"ERRO NO COMANDO '{action}': {res['error']}")
                
                current_input = "\n\n".join(results)
                if self.status_callback: self.status_callback("Analisando...")
                
            except Exception as e:
                if self.ui_callback: self.ui_callback(f"❌ Erro: {str(e)}")
                break

# --- INTERFACE GRÁFICA ---

class ChatMessage(ctk.CTkFrame):
    def __init__(self, parent, message, is_user=False, **kwargs):
        super().__init__(parent, fg_color="transparent", **kwargs)
        bubble_color = COLORS["user_bubble"] if is_user else COLORS["ai_bubble"]
        self.bubble = ctk.CTkFrame(self, fg_color=bubble_color, corner_radius=16)
        self.text = ctk.CTkLabel(self.bubble, text=message, font=ctk.CTkFont(size=14), text_color="#fff", wraplength=450, justify="left")
        self.text.pack(padx=16, pady=10)
        self.bubble.pack(side="right" if is_user else "left", padx=10, pady=5)

class JarvisUI(ctk.CTk):
    def __init__(self):
        super().__init__()
        self.title("JARVIS BRAIN AI")
        self.geometry("900x700")
        self.configure(fg_color=COLORS["bg_dark"])
        
        self.config = JarvisConfig.load()
        self.jarvis = None
        self.current_view = "chat"
        self.is_processing = False

        self._create_widgets()
        threading.Thread(target=self._init_brain, daemon=True).start()

    def _create_widgets(self):
        # Header
        self.header = ctk.CTkFrame(self, fg_color=COLORS["bg_medium"], height=70, corner_radius=0)
        self.header.pack(fill="x")
        self.header.pack_propagate(False)
        
        lbl_title = ctk.CTkLabel(self.header, text="JARVIS BRAIN", font=ctk.CTkFont(size=24, weight="bold"), text_color=COLORS["accent_cyan"])
        lbl_title.pack(side="left", padx=20)
        
        self.status_indicator = ctk.CTkLabel(self.header, text="●", font=ctk.CTkFont(size=20), text_color=COLORS["accent_orange"])
        self.status_indicator.pack(side="left")
        
        self.status_lbl = ctk.CTkLabel(self.header, text="Inicializando...", font=ctk.CTkFont(size=12), text_color=COLORS["text_secondary"])
        self.status_lbl.pack(side="right", padx=10)
        
        self.btn_settings = ctk.CTkButton(self.header, text="⚙", font=ctk.CTkFont(size=20), width=40, fg_color="transparent", command=self._toggle_settings)
        self.btn_settings.pack(side="right", padx=10)

        # Main Container
        self.container = ctk.CTkFrame(self, fg_color="transparent")
        self.container.pack(fill="both", expand=True)

        # Chat View
        self.chat_view = ctk.CTkFrame(self.container, fg_color="transparent")
        self.chat_view.pack(fill="both", expand=True)
        self.chat_scroll = ctk.CTkScrollableFrame(self.chat_view, fg_color=COLORS["bg_medium"], corner_radius=16, border_width=1, border_color=COLORS["border"])
        self.chat_scroll.pack(fill="both", expand=True, padx=20, pady=20)

        # Input Area
        self.input_frame = ctk.CTkFrame(self, fg_color=COLORS["bg_medium"], height=80, corner_radius=0)
        self.input_frame.pack(fill="x")
        self.entry = ctk.CTkEntry(self.input_frame, placeholder_text="Digite sua ordem, Senhor...", height=45, fg_color=COLORS["bg_light"], border_color=COLORS["border"], corner_radius=12)
        self.entry.pack(side="left", fill="x", expand=True, padx=20, pady=15)
        self.btn_send = ctk.CTkButton(self.input_frame, text="ENVIAR", width=100, height=45, fg_color=COLORS["accent_cyan"], text_color=COLORS["bg_dark"], font=ctk.CTkFont(weight="bold"), command=self._on_send)
        self.btn_send.pack(side="right", padx=(0, 20))
        self.bind("<Return>", lambda e: self._on_send())

        # Settings View (hidden)
        self.settings_view = ctk.CTkFrame(self.container, fg_color=COLORS["bg_medium"], corner_radius=16)
        ctk.CTkLabel(self.settings_view, text="CONFIGURAÇÕES", font=ctk.CTkFont(size=20, weight="bold"), text_color=COLORS["accent_cyan"]).pack(pady=20)
        ctk.CTkLabel(self.settings_view, text="Gemini API Key:", text_color="#fff").pack(pady=(20, 5))
        self.key_entry = ctk.CTkEntry(self.settings_view, width=400, show="*", fg_color=COLORS["bg_light"])
        self.key_entry.insert(0, self.config.get("api_key", ""))
        self.key_entry.pack(pady=10)
        ctk.CTkButton(self.settings_view, text="SALVAR", fg_color=COLORS["success"], command=self._save_config).pack(pady=20)

    def _toggle_settings(self):
        if self.current_view == "chat":
            self.chat_view.pack_forget(); self.input_frame.pack_forget()
            self.settings_view.pack(fill="both", expand=True, padx=20, pady=20)
            self.btn_settings.configure(text="🏠")
            self.current_view = "settings"
        else:
            self.settings_view.pack_forget()
            self.chat_view.pack(fill="both", expand=True); self.input_frame.pack(fill="x")
            self.btn_settings.configure(text="⚙")
            self.current_view = "chat"

    def _save_config(self):
        self.config["api_key"] = self.key_entry.get().strip()
        if JarvisConfig.save(self.config):
            self._add_msg("✅ Configurações salvas. Reiniciando...")
            self._toggle_settings()
            threading.Thread(target=self._init_brain, daemon=True).start()

    def _add_msg(self, text, is_user=False):
        msg = ChatMessage(self.chat_scroll, text, is_user)
        msg.pack(fill="x", pady=2)
        self.after(100, lambda: self.chat_scroll._parent_canvas.yview_moveto(1.0))

    def _set_status(self, text, active=True):
        self.status_lbl.configure(text=text)
        self.status_indicator.configure(text_color=COLORS["success"] if active else COLORS["error"])

    def _init_brain(self):
        try:
            w_path = WRAPPER_PATH
            if not os.path.exists(w_path):
                # Tentativa de extração se estiver no EXE
                temp_dir = os.path.join(tempfile.gettempdir(), "JarvisWrapper")
                w_path = os.path.join(temp_dir, "JarvisWrapper.exe")
                if getattr(sys, 'frozen', False):
                    import zipfile
                    zip_p = get_resource_path("wrapper.zip")
                    if os.path.exists(zip_p):
                        os.makedirs(temp_dir, exist_ok=True)
                        with zipfile.ZipFile(zip_p, 'r') as z: z.extractall(temp_dir)
            
            wrapper = JarvisWrapper(w_path)
            self.jarvis = JarvisBrain(
                wrapper, 
                ui_callback=lambda t: self.after(0, lambda: self._add_msg(t)),
                status_callback=lambda s: self.after(0, lambda: self._set_status(s))
            )
            self.after(0, lambda: self._set_status("Online", True))
        except Exception as e:
            self.after(0, lambda: self._set_status(f"Erro: {str(e)[:20]}", False))

    def _on_send(self):
        if self.is_processing: return
        msg = self.entry.get().strip()
        if not msg: return
        self.entry.delete(0, "end")
        self._add_msg(msg, True)
        self.is_processing = True
        self.btn_send.configure(state="disabled")
        threading.Thread(target=self._process, args=(msg,), daemon=True).start()

    def _process(self, msg):
        if self.jarvis:
            self.jarvis.process_message(msg)
        else:
            self.after(0, lambda: self._add_msg("Sistema offline. Verifique a API Key."))
        self.after(0, self._done)

    def _done(self):
        self.is_processing = False
        self.btn_send.configure(state="normal")
        self._set_status("Online")

if __name__ == "__main__":
    app = JarvisUI()
    app.mainloop()
