# Estado do projeto

Atualizado em 13 de dezembro de 2026.

## Versão

`0.2.0-rc.2` é o segundo release candidate público do WarOne Launcher. O alvo é Windows x64 e o cliente Warface BR `1.11700.452.21500`. Outras builds não foram verificadas.

## Implementado

- Login XMPP antes de abrir o cliente.
- Verificação rápida e reparo integral de arquivos a partir do manifesto do servidor.
- Perfil, patente, moedas, clã, notícias e rankings pela API configurada.
- Configuração local, idioma PT/EN/RU, tema e opção para lembrar credenciais com DPAPI.
- Seletor de idioma centralizado na tela de entrada e bandeiras locais licenciadas sob MIT.
- Galeria de capturas em PT/EN/RU com campos de conta e perfil mascarados.
- Scripts para configurar, operar, verificar e empacotar um servidor privado.

## Validação desta versão

- A compilação Release do RC2 passou no SDK .NET 10 com zero avisos e erros; o pacote autocontido Windows x64 foi gerado.
- Os projetos auxiliares de teste compilam; os testes que iniciam o jogo ou consultam uma instalação local exigem servidor, cliente e credenciais de teste próprios e não fazem parte da validação automática do release.
- O fluxo completo com o servidor não foi repetido para este pacote público.

## Limitações conhecidas

- A validação de certificado TLS está desativada no login XMPP e na API de perfil. A conexão é cifrada, mas o servidor não é autenticado; um intermediário ativo pode capturar credenciais. Use somente numa rede privada confiável até a implementação de validação ou pinagem do certificado.
- A API HTTP do IgEmulator e o MongoDB não são serviços para exposição pública. Siga [SECURITY.md](../SECURITY.md) e mantenha as portas administrativas em loopback.
- O reparo verifica arquivos inteiros. Alterações em arquivos grandes podem exigir baixar o arquivo completo.
- Não há instalador do Windows nem atualização automática do próprio launcher.
- Imagens de jogo e o ícone original não são distribuídos. As três bandeiras do seletor vêm de `flag-icons`, sob MIT.
- As capturas de interface preservam a resolução original; dados de conta/perfil e metadados PNG foram removidos antes da publicação.

## Documentação

| Preciso | Documento |
|---|---|
| Instalar e usar o launcher | [README](../README.md) |
| Hospedar o servidor | [Guia do servidor](../servidor/README.md) |
| Entender as rotas da API | [API](API.md) |
| Ver próximos passos | [Roadmap](ROADMAP.md) |
| Contribuir | [CONTRIBUTING](../CONTRIBUTING.md) |
| Relatar vulnerabilidade | [SECURITY](../SECURITY.md) |
