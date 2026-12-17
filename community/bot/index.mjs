import { Client, Events, GatewayIntentBits, MessageFlags, Routes, ActivityType } from 'discord.js';
import { readFileSync } from 'node:fs';
import config from './server.json' with { type: 'json' };
import * as cards from './cards.mjs';
import * as social from './social.mjs';
import { checkRoleSet, changes, selectionReply, welcome } from './roles.mjs';

const commands = [
  { name: 'help', description: 'Quick start and commands', description_localizations: { vi: 'Hướng dẫn các lệnh và cách chơi' } },
  { name: 'roles', description: 'Change your languages and community roles', description_localizations: { vi: 'Thay đổi ngôn ngữ và vai trò của bạn' } },
  ...cards.commands, ...social.commands,
];
const client = new Client({
  intents: [GatewayIntentBits.Guilds],
  allowedMentions: { parse: [], repliedUser: false },
  presence: { activities: [{ type: ActivityType.Playing, name: 'Meme Duel · /help' }] },
});
const busy = new Set();
const errorCode = error => Number.isInteger(error?.code) ? error.code : 'unknown';
const privateReply = { flags: MessageFlags.Ephemeral };
const log = s => console.log(new Date().toISOString(), s);

async function validate(guild) {
  const roles = await guild.roles.fetch();
  const channels = await guild.channels.fetch();
  checkRoleSet(guild, roles, channels);
}

async function setup(guild) {
  await validate(guild);
  const route = Routes.applicationGuildCommands(config.appId, config.guildId);
  const live = await client.rest.get(route);
  if (live.some(item => !commands.some(row => row.name === item.name))) throw Error('Unknown command');
  const installed = await client.rest.put(route, { body: commands });
  log('Commands registered ' + installed.map(c => c.name).join(' '));
  const start = await guild.channels.fetch(config.startId);
  if (start.name !== 'start-here' || start.guildId !== guild.id) throw Error('Unexpected channel');
  const existing = (await start.messages.fetch({ limit: 50 })).find(m =>
    m.author.id === config.appId && m.components.some(row =>
      row.components.some(c => c.customId === 'md:roles:v1')));
  const message = existing ? await existing.edit(welcome) : await start.send(welcome);
  log('Role menu ' + message.id);
}

async function roles(interaction) {
  const editing = interaction.isStringSelectMenu();
  if (busy.has(interaction.user.id)) return interaction.reply({ ...privateReply, content: 'Please wait · Vui lòng đợi' });
  busy.add(interaction.user.id);
  try {
    if (editing) await interaction.deferUpdate();
    else await interaction.deferReply(privateReply);
    const guild = interaction.guild;
    const member = await guild.members.fetch({ user: interaction.user.id, force: true });
    if (editing) {
      await validate(guild);
      const diff = changes(interaction.customId, interaction.values, member.roles.cache);
      // Individual PUT/DELETE calls preserve moderator and third-party roles, including concurrent changes.
      for (const id of diff.add) await member.roles.add(id, 'Self-service selection');
      for (const id of diff.remove) await member.roles.remove(id, 'Self-service selection');
    }
    const updated = editing ? await guild.members.fetch({ user: member.id, force: true }) : member;
    return await interaction.editReply(selectionReply(updated.roles.cache, interaction.locale === 'vi'));
  } finally {
    busy.delete(interaction.user.id);
  }
}

async function respond(interaction) {
  if (!interaction.inCachedGuild() || interaction.guildId !== config.guildId || interaction.user.bot) return;
  const locale = interaction.locale;
  const name = interaction.commandName;
  if (interaction.isAutocomplete()) {
    return interaction.respond(cards.suggest(name, interaction.options.getFocused(), locale));
  }
  if (interaction.isButton() && interaction.customId === 'md:roles:v1' ||
      interaction.isStringSelectMenu() && interaction.customId.startsWith('md:') ||
      interaction.isChatInputCommand() && name === 'roles') return roles(interaction);
  if (!interaction.isChatInputCommand()) return;
  if (name === 'help') return interaction.reply({ ...welcome, ...privateReply });
  if (name === 'card' || name === 'deck')
    return interaction.reply({ ...privateReply, ...cards.answer(name, interaction.options.getString('query', true), locale) });
  await social.handle(interaction);
}

client.on(Events.InteractionCreate, i => {
  respond(i).catch(async error => {
    log('Interaction error ' + errorCode(error));
    if (i.isAutocomplete()) return;
    const content = 'Please try again or contact a moderator. · Hãy thử lại hoặc báo điều hành viên.';
    try {
      if (i.deferred || i.replied) await i.followUp({ ...privateReply, content });
      else await i.reply({ ...privateReply, content });
    } catch { /* Interaction expired. */ }
  });
});
client.on(Events.Error, error => log('Client error ' + errorCode(error)));
client.once(Events.ClientReady, async c => {
  try {
    if (c.user.id !== config.appId) throw Error('Unexpected identity');
    const guild = c.guilds.cache.get(config.guildId);
    if (!guild) throw Error('Missing guild');
    if (process.argv.includes('--setup')) await setup(guild);
    else await validate(guild);
    log('READY ' + guild.id);
    if (process.argv.includes('--setup') || process.argv.includes('--check')) await c.destroy();
  } catch (error) {
    log('Startup failed ' + errorCode(error));
    await c.destroy();
    process.exitCode = 1;
  }
});
try {
  // The Windows runner passes a protected token through stdin only.
  const token = readFileSync(0, 'utf8').trim();
  if (!token) throw Error('Missing token');
  await client.login(token);
} catch {
  log('Unable to authenticate');
  await client.destroy();
  process.exitCode = 1;
}
