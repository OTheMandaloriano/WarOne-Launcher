# Segurança

## Relatando uma falha

Se encontrar uma falha de segurança, **não abra uma issue pública**. Use a aba Security do repositório, em "Report a vulnerability", ou entre em contato em privado com quem mantém o projeto.

Descreva o que acontece, como reproduzir e qual o impacto. Resposta em até 7 dias.

---

## O que este projeto protege

O launcher lida com a senha do jogador. As decisões tomadas:

**A senha de "lembrar de mim" é cifrada pela DPAPI do Windows**, no escopo do usuário. O arquivo copiado para outra máquina, ou lido por outra conta do Windows, não serve para nada. Isso não o transforma em cofre (quem já estiver dentro da conta consegue ler), mas é muito melhor que texto puro e não exige pedir uma senha mestra à pessoa.

**A senha trafega dentro do TLS.** O launcher faz STARTTLS antes de enviar qualquer credencial.

**A validação do certificado é dispensada**, porque o servidor usa certificado próprio. Isso é uma escolha consciente, não um descuido: a mesma senha é enviada em seguida pelo jogo, pelo mesmo canal e com a mesma dispensa, e o servidor é escolhido por quem usa, no arquivo de configuração. Um servidor hostil nessa posição já teria a senha de qualquer forma.

---

## Limitações conhecidas do emulador

Estas não são falhas do launcher, mas de quem hospeda o servidor. Estão aqui porque afetam qualquer pessoa que use este projeto.

### A porta 8081 não tem autenticação nenhuma

O `XmppServerTcp` do emulador abre uma API HTTP na porta 8081. Quem alcança essa porta consegue, sem senha:

| Endereço | O que faz |
|---|---|
| `/settoken` | Entrar como qualquer jogador |
| `/getaccount` | Ler login, **senha** e token de quem está online |
| `/kick` | Derrubar qualquer jogador |

**Essa porta nunca pode sair da máquina do servidor.** Ela vem restrita a `127.0.0.1` de fábrica; mantenha assim.

Detalhe que reforça o cuidado: o código lê uma configuração chamada `allowedIps`, que existiria para restringir o acesso a essa API. O valor é lido e **nunca usado**. A proteção parece existir e não existe.

Os scripts em `servidor/` bloqueiam essa porta no firewall, e o `VERIFICAR-SAUDE` avisa se ela ficar exposta.

### As senhas dos serviços internos são públicas

As senhas de `masterserver`, `dedicated` e dos componentes vêm no código do emulador, que está publicado no GitHub. Não são secretas e não adianta trocá-las. O que protege é elas só aceitarem conexão de `127.0.0.1`.

### O Node embutido está desatualizado

O emulador traz o Node 13.14, de 2020, sem correção de segurança há anos. Trocar por uma versão atual provavelmente o quebra, porque depende de bibliotecas antigas. A forma de conviver com isso é não expor nada além da porta 5222.

### O MongoDB não tem autenticação

Vem assim de fábrica e escuta só em `127.0.0.1`, o que basta, desde que a porta continue fechada.

---

## Recomendações para quem hospeda

**Exponha apenas o necessário:** TCP 5222 (login) e UDP 64001 a 64004 (partidas). Nada mais.

**Confira os dois firewalls.** O do Windows e o do painel do provedor da VPS, se houver.

**Restrinja o acesso remoto.** O RDP é o alvo mais atacado de uma máquina Windows exposta. Se o painel do provedor permitir, limite ao seu próprio IP.

**Não divulgue o endereço publicamente.** É um servidor privado; IP divulgado atrai varredura automática.

---

## Pendências conhecidas

**O ícone do executável é arte da Crytek e da Level Up**, usado temporariamente enquanto o repositório é privado. **Precisa ser substituído por arte própria antes de qualquer publicação.**
