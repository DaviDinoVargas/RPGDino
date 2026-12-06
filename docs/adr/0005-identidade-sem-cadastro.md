# ADR 0005 — Identidade de jogador sem cadastro e sessão do mestre por loopback

**Status:** aceito · **Data:** 2026-12-04

## Contexto
Jogadores não devem criar conta, mas precisam voltar à mesa sem nova aprovação. O mestre precisa de privilégios sem senha extra.

## Decisão
- **Jogador**: ao informar o nome, recebe `identityId` + segredo aleatório (256 bits) guardados no IndexedDB do navegador; o servidor guarda só o hash PBKDF2. O segredo é trocado por JWTs curtos (12 h para identidade, 2 h para sala, com geração de acesso).
- **Mestre**: `POST /api/anfitriao/sessao` só responde a requisições originadas no próprio computador (loopback, `Host` local, sem cabeçalhos de proxy).
- Tokens assinados com HMAC-SHA256 usando uma chave aleatória por instalação (`Settings/signing.key`).

## Alternativas
- **Contas com e-mail e senha**: atrito desnecessário para uma mesa entre amigos; exigiria recuperação de senha.
- **Senha de mestre**: proteção redundante para quem já está no computador.

## Consequências
- Limpar os dados do navegador cria uma nova identidade (o mestre aprova de novo).
- Revogar uma identidade a invalida imediatamente em todo o servidor.
