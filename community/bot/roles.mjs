import config from './server.json' with { type: 'json' };

export const menuIds = { 'md:languages:v1': 'languages', 'md:activities:v1': 'activities' };
const allRoles = [...config.languages, ...config.activities];
export function checkRoleSet(guild, roleMap, channels) {
  const me = guild.members.me;
  const moderator = roleMap.get(config.moderatorId);
  if (guild.id !== config.guildId || !me || !moderator || me.roles.highest.position >= moderator.position ||
      !me.permissions.has('ManageRoles') || me.permissions.has('Administrator')) throw Error('Unexpected bot role');
  if (new Set(allRoles.map(x => x.id)).size !== allRoles.length) throw Error('Duplicate role');
  for (const item of allRoles) {
    const role = roleMap.get(item.id);
    if (!role || role.name !== item.name || !role.editable || role.managed || role.mentionable ||
        role.permissions.bitfield !== 0n || role.position >= me.roles.highest.position ||
        item.id === config.moderatorId || item.id === config.guildId) throw Error('Unsafe role');
    // A permissionless role can still confer private-channel access via overwrites.
    for (const ch of channels.values()) {
      const rule = ch?.permissionOverwrites?.cache.get(role.id);
      if (rule && rule.allow.bitfield !== 0n) throw Error('Unexpected channel override');
    }
  }
}

export function changes(menuId, chosen, current) {
  if (!Object.hasOwn(menuIds, menuId)) throw Error('Invalid menu');
  const options = config[menuIds[menuId]];
  const desired = new Set(chosen);
  if (desired.size !== chosen.length || (!desired.size && menuIds[menuId] === 'languages') ||
      chosen.some(id => !options.some(row => row.id === id))) throw Error('Invalid selection');
  const ids = options.map(row => row.id);
  return {
    add: ids.filter(id => desired.has(id) && !current.has(id)),
    remove: ids.filter(id => !desired.has(id) && current.has(id)),
  };
}

export function menus(current, vi) {
  return Object.entries(menuIds).map(([custom_id, group]) => {
    const languages = group === 'languages';
    return { type: 1, components: [{
      type: 3, custom_id, min_values: languages ? 1 : 0, max_values: config[group].length,
      placeholder: languages ? (vi ? 'Chọn ngôn ngữ' : 'Select languages') :
        (vi ? 'Chọn vai trò cộng đồng' : 'Choose community roles'),
      options: config[group].map(({ id, name }) => ({ label: name, value: id, default: current.has(id) })),
    }] };
  });
}

export function selectionReply(current, vi) {
  const links = config.languages.filter(l => current.has(l.id)).map(l => '<#' + l.channel + '>');
  const labels = config.activities.filter(r => current.has(r.id)).map(r => r.name);
  return {
    content: [vi ? '**Ngôn ngữ và vai trò của bạn**' : '**Your languages and roles**',
      vi ? 'Chọn tất cả mục muốn giữ trong từng danh sách. Bỏ chọn để gỡ vai trò.' :
           'Select everything you want to keep in each list. Unselect a role to remove it.',
      links.join(' · '), labels.join(' · ')].filter(Boolean).join('\n'),
    components: menus(current, vi), allowedMentions: { parse: [] },
  };
}

export const welcome = {
  embeds: [{
    color: 0x58efc4, title: 'Meme Duel   /   Choose your table',
    description: 'Pick your language and community roles below. You can change them anytime with **/roles**.\nChọn ngôn ngữ và vai trò bên dưới. Bạn có thể đổi bằng **/roles** bất cứ lúc nào.',
    fields: [
      { name: 'Start here · Bắt đầu', value: '<#' + config.rulesId + '>  ·  [Game & Studio](https://jamesteven404.github.io/meme-duel/)  ·  [GitHub](https://github.com/JameSteven404/meme-duel)' },
      { name: 'Commands · Lệnh', value: '**/card** Q15   ·   **/deck** meo   ·   **/duel**   ·   **/poll**   ·   **/help**' },
    ],
  }],
  components: [{ type: 1, components: [
    { type: 2, style: 1, custom_id: 'md:roles:v1', label: 'Languages & roles · Ngôn ngữ và vai trò' },
    { type: 2, style: 5, url: 'https://jamesteven404.github.io/meme-duel/', label: 'Play · Chơi' },
  ] }], allowedMentions: { parse: [] },
};
