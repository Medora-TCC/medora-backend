// Roda dentro do container do Documenso, chamado por criar-conta-dev.sh.
// Usa as funções do próprio Documenso para criar o usuário, que também cria a organização e o time dele.

const lib = '/app/apps/remix/build/server/hono/packages';
const { prisma } = await import(`${lib}/prisma/index.js`);
const { createUser } = await import(`${lib}/lib/server-only/user/create-user.js`);
const { hashString } = await import(`${lib}/lib/server-only/auth/hash.js`);

const { CONTA_NOME: nome, CONTA_EMAIL: email, CONTA_SENHA: senha, CONTA_TOKEN: token } = process.env;

let user = await prisma.user.findFirst({ where: { email } });

if (user) {
  console.log(`Conta ${email} já existe.`);
} else {
  user = await createUser({ name: nome, email, password: senha });
  console.log(`Conta ${email} criada.`);
}

if (!user.emailVerified) {
  await prisma.user.update({ where: { id: user.id }, data: { emailVerified: new Date() } });
}

// O Documenso guarda só o hash do token, por isso dá para fixar o valor.
const tokenHash = hashString(token);

if (await prisma.apiToken.findFirst({ where: { token: tokenHash } })) {
  console.log('Token de API já existe.');
} else {
  const team = await prisma.team.findFirst({
    where: { organisation: { ownerUserId: user.id, type: 'PERSONAL' } },
  });

  if (!team) {
    console.error(`A conta ${email} não tem time pessoal; não dá para criar o token.`);
    process.exit(1);
  }

  await prisma.apiToken.create({
    data: { name: 'medora-dev', token: tokenHash, userId: user.id, teamId: team.id },
  });
  console.log('Token de API criado.');
}

process.exit(0);
