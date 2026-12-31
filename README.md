<h1 align="center" style="font-weight: bold;">Medicines 💊</h1>

<p align="center">
 <a href="#tech">Technologies</a> • 
 <a href="#started">Getting Started</a> • 
 <a href="#contribute">Contribute</a>
</p>

<p align="center">
    <b>Medicines is a project aimed at helping users manage their medications efficiently. It provides features to track quantities, schedule dosage times, view registered medicines, and easily add or remove them.</b>
</p>

<h2 id="tech">💻 Technologies</h2>

- .NET 8
- Docker
- Docker Compose
- Postgres
- Background Service
- telegrambots
- Entity Framework Core
- Moq


<h2 id="started">🚀 Getting started</h2>

<h3> Commands </h3>
- <b>/start [username]</b> - Inicia a interação com o bot e registra o usuário com o nome de usuário especificado. <br>
- <b>/rename [novo username]</b> - Altera o nome de usuário registrado. <br>
- <b>/add [remédio] [quantidade] [horário] </b> - Adiciona um remédio com a quantidade especificada e um horário para tomar. Máximo de 1000 comprimidos. <br>
- <b>/remove [remédio]</b> - Remove um remédio da lista. Se não encontrar, sugere até 5 com nomes parecidos. <br>
- <b>/lookup [remédio]</b> - Procura por um remédio específico. Se não encontrar, sugere até 5 com nomes parecidos. <br>
- <b>/list</b> - Exibe a lista de remédios. <br>
- <b>/pills [remédio] [quantidade]</b> - Adiciona uma quantidade de comprimidos a um remédio existente, ou remove se for negativa. Máximo de 1000 por vez. Se não encontrar o remédio, sugere até 5 com nomes parecidos. <br>
- <b>/addtime [remédio] [horário]</b> - Adiciona mais um horário a um remédio existente. Se não encontrar o remédio, sugere até 5 com nomes parecidos. <br>
- <b>/removetime [remédio] [horário]</b> - Remove um dos horários de um remédio existente. Se não encontrar o remédio, sugere até 5 com nomes parecidos. <br>
- <b>/schedule [remédio] [horário atual] [novo horário]</b> - Troca um horário de um remédio existente. O horário atual pode ser omitido se houver apenas um. Se não encontrar o remédio, sugere até 5 com nomes parecidos. <br>
- <b>/update [remédio] [quantidade]</b> - Define a quantidade de um remédio existente. Máximo de 1000 comprimidos. Se não encontrar o remédio, sugere até 5 com nomes parecidos. <br>
- <b>/help</b> - Exibe esta mensagem de ajuda. <br>
<br>
É preciso se registrar com <b>/start [username]</b> antes de usar os demais comandos. <br>
O nome do remédio pode ter letras e números, com cada palavra começando por uma letra. Exemplo: vitamina D3. <br>
O bot envia um lembrete em cada horário cadastrado (horário de São Paulo). O lembrete se repete a cada 5 minutos, até 3 vezes, ou até você tocar em <b>Parar lembrete</b>. <br>
Os comprimidos são descontados automaticamente em cada horário; o botão apenas para o lembrete. <br>
Quando restam menos de 5 comprimidos de um remédio, o bot avisa a cada 2 horas, das 8h às 22h, até que ele seja reabastecido. Esse aviso chega sem som, para que só a hora do remédio faça barulho. <br>
<br>
Obs: the bot talks with the user in portuguese

<h3> Examples</h3>

- <b>/start usertest</b>
- <b>/rename newusertest</b>
- <b>/add dipirona 20 10:00</b>
- <b>/remove dipirona</b>
- <b>/lookup dipirona</b>
- <b>/list</b>
- <b>/pills dipirona 5</b>
- <b>/pills dipirona -5</b>
- <b>/addtime dipirona 20:00</b>
- <b>/removetime dipirona 20:00</b>
- <b>/schedule dipirona 13:00</b>
- <b>/schedule dipirona 13:00 14:00</b>
- <b>/update dipirona 30</b>
- <b>/help</b>

<h3>Prerequisites</h3>

- .NET 8
- Docker
- Telegram Bot Token

<h3>Cloning</h3>

How to clone your project

```bash
git clone https://github.com/ThiagoFBastos/Medicines.git
```

<h3>Config .env variables</h2>

Use the `.env-example` as reference to create your configuration file `.env` with your Credentials

<h3>Starting</h3>

How to start your project

```bash
docker compose up --build
```

<h2 id="contribute">📫 Contribute</h2>

1. `git clone https://github.com/ThiagoFBastos/Medicines.git`
2. `git checkout -b feature/NAME`
3. Follow commit patterns
4. Open a Pull Request explaining the problem solved or feature made, if exists, append screenshot of visual modifications and wait for the review!

<h3>Documentations that might help</h3>

[📝 How to create a Pull Request](https://www.atlassian.com/br/git/tutorials/making-a-pull-request)

[💾 Commit pattern](https://gist.github.com/joshbuchea/6f47e86d2510bce28f8e7f42ae84c716)