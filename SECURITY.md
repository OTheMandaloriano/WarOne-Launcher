<!-- idiomas -->
<p align="right">
<a href="SECURITY.md"><img src="https://api.iconify.design/flag/br-4x3.svg?width=24" alt="Português" title="Português" /></a>
<a href="docs/idiomas/en/SECURITY.md"><img src="https://api.iconify.design/flag/us-4x3.svg?width=24" alt="English" title="English" /></a>
<a href="docs/idiomas/ru/SECURITY.md"><img src="https://api.iconify.design/flag/ru-4x3.svg?width=24" alt="Русский" title="Русский" /></a>
</p>
<!-- /idiomas -->

# Política de segurança

## Relatar uma vulnerabilidade

Use o [formulário privado de segurança do GitHub](https://github.com/OTheMandaloriano/WarOne-Launcher/security/advisories/new). Não publique detalhes de exploração em issues ou no Discord. Inclua a versão afetada, o impacto e passos de reprodução sem anexar senhas, tokens ou dados de jogadores.

## Dados e limites conhecidos

- A opção “Lembrar de mim” protege a senha com DPAPI no escopo da conta Windows atual. Processos executados nessa conta ainda podem acessar a senha em memória.
- A validação do certificado TLS está desativada tanto no login XMPP quanto na API de perfil. A conexão cifra o tráfego, mas não confirma a identidade do servidor; uma interceptação ativa pode capturar credenciais. Até haver validação ou pinagem do certificado, use somente uma rede privada confiável e não use credenciais reais em redes públicas.
- A API HTTP do IgEmulator na porta 8081 não tem autenticação. Rotas como `/getaccount` podem expor credenciais e tokens. Mantenha a API e o MongoDB restritos a `127.0.0.1`; não encaminhe essas portas para a Internet.
- O IgEmulator inclui componentes antigos, entre eles Node.js 13.14, e o MongoDB padrão não exige autenticação. O firewall e o isolamento local são parte obrigatória da configuração do servidor.

## Operação do servidor

Exponha somente as portas necessárias para o cliente e as partidas. Revise os firewalls do Windows e do provedor. Os scripts de saúde do repositório verificam alguns desses limites, mas não substituem uma revisão da configuração da VPS.

Falhas funcionais sem impacto de segurança podem ser registradas em [Issues](https://github.com/OTheMandaloriano/WarOne-Launcher/issues/new/choose). Não inclua credenciais, IPs privados nem logs com dados de jogadores.
