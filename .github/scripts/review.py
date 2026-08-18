import os
import google.generativeai as genai

genai.configure(api_key=os.environ["GEMINI_API_KEY"])

model = genai.GenerativeModel('gemini-3.6-flash')

with open("pr_diff.txt", "r") as f:
    diff = f.read()

if not diff.strip():
    print("Nenhuma alteração detectada no diff para revisar.")
    exit(0)

prompt = f"""
Você é um desenvolvedor sênior realizando um code review. 
Analise o seguinte diff (alterações) de um Pull Request.

Seu objetivo:
1. Identificar potenciais bugs, falhas de segurança ou problemas de performance.
2. Sugerir melhorias de legibilidade ou boas práticas.
3. Ignorar arquivos gerados automaticamente (ex: package-lock.json).
4. Ignorar arquivos na pasta .github
5. Se o código estiver perfeito, apenas elogie de forma breve.

Formate sua resposta em Markdown para ser lida no GitHub.

Aqui está o diff:
{diff}
"""

try:
    response = model.generate_content(prompt)
    print(response.text)
except Exception as e:
    print(f"Erro ao processar o review com o Gemini: {e}")