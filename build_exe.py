import os
import sys
import subprocess
import shutil

def build():
    print("--- JARVIS BRAIN EXE BUILDER ---")
    
    # Nome do arquivo principal
    main_script = "jarvis_brain.py"
    app_name = "JarvisAI"
    
    if not os.path.exists(main_script):
        print(f"Erro: {main_script} não encontrado.")
        return

    # Verificar se o PyInstaller está instalado
    try:
        import PyInstaller
    except ImportError:
        print("PyInstaller não encontrado. Instalando...")
        subprocess.run([sys.executable, "-m", "pip", "install", "pyinstaller"], check=True)

    # Limpar builds antigos
    for folder in ["build", "dist"]:
        if os.path.exists(folder):
            print(f"Limpando pasta {folder}...")
            shutil.rmtree(folder, ignore_errors=True)

    # Obter o caminho do CustomTkinter para incluir no build
    try:
        import customtkinter
        ctk_path = os.path.dirname(customtkinter.__file__)
    except ImportError:
        print("CustomTkinter não encontrado. Por favor, instale com 'pip install customtkinter'")
        return
    
    print(f"Iniciando build do {app_name}...")
    
    # Comando do PyInstaller
    cmd = [
        "pyinstaller",
        "--noconsole",
        "--onefile",
        f"--name={app_name}",
        f"--add-data={ctk_path};customtkinter/",
        "--add-data=wrapper.zip;.",
        main_script
    ]

    print(f"Executando comando: {' '.join(cmd)}")
    result = subprocess.run(cmd)

    if result.returncode == 0:
        print("\n" + "="*30)
        print(f"SUCESSO! Executável criado em: dist/{app_name}.exe")
        print("="*30)
    else:
        print("\n" + "!"*30)
        print("ERRO no build.")
        print("!"*30)
        sys.exit(1)

if __name__ == "__main__":
    build()
