# Update

Aplicativo WPF compartilhado para baixar e aplicar pacotes de atualizacao dos modulos SIG. Usa .NET 10 Desktop e a biblioteca BibliotecasSIG.

## Estrutura e dependencias

- `App.xaml.cs`: recebe e valida os argumentos iniciais.
- `MainWindow.xaml.cs`: download, progresso e aplicacao da atualizacao.
- `Update.csproj` e `Update.sln`: projeto e solucao.

Mantenha `Update/` e `BibliotecasSIG/` como pastas irmas. Requer Windows e SDK .NET 10 para compilar; a estacao deve ter o runtime Desktop compativel.

```powershell
dotnet restore Update.sln
dotnet build Update.sln -c Release
```

## Acionamento

O aplicativo principal inicia o atualizador com dois argumentos: o JSON de `UpdateInfo` e o nome do executavel principal. O contrato esta em BibliotecasSIG. Sem argumentos suficientes, a execucao Release apresenta erro e encerra. Em Debug existem argumentos de exemplo com localhost; eles nao representam uma publicacao real.

O fluxo baixa o pacote e fecha as instancias do aplicativo alvo antes de aplicar a atualizacao. Valide caminho, permissoes de escrita, pacote e executavel alvo em uma instalacao de homologacao. Nao execute testes contra a pasta usada pelos usuarios.

## Distribuicao e validacao

O atualizador e referenciado e distribuido pelos projetos consumidores. O endereco do manifesto e escolhido pelo aplicativo principal; mudar somente este repositorio nao substitui configuracoes dos consumidores.

Teste download interrompido, pacote invalido, aplicativo em uso, acesso negado e reinicializacao do modulo antes de distribuir alteracoes. Nunca versione credenciais, pacotes ou dados de estacoes.
