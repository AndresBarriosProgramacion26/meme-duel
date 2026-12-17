import { test } from 'node:test';
import assert from 'node:assert/strict';
import config from '../server.json' with { type: 'json' };
import { changes, checkRoleSet, menus, selectionReply } from '../roles.mjs';
const [first, second] = config.activities;
const [vietnamese] = config.languages;
const { guildId, moderatorId } = config;
const guild = {
  id: guildId,
  members: { me: { roles: { highest: { position: 16 } }, permissions: { has: p => p === 'ManageRoles' } } },
};
function base() {
  const items = [...config.activities, ...config.languages];
  const roles = new Map(items.map(item => [item.id, { ...item, editable: true, position: 1, permissions: { bitfield: 0n } }]));
  roles.set(moderatorId, { position: 17 });
  return roles;
}
test('role menu shows current choices and keeps separate groups', () => {
  const current = new Set([moderatorId, vietnamese.id, second.id]);
  assert.deepEqual(changes('md:activities:v1', [first.id], current), { add: [first.id], remove: [second.id] });
  assert.deepEqual(changes('md:activities:v1', [], current), { add: [], remove: [second.id] });
  assert.deepEqual(changes('md:languages:v1', [vietnamese.id], current), { add: [], remove: [] });
  const rows = menus(current, false);
  assert.deepEqual(rows.map(x => x.components[0].options.length), [11,4]);
  assert.equal(rows[0].components[0].options[0].default, true);
  assert(!JSON.stringify(selectionReply(current, true)).includes(moderatorId));
});
test('reject unknown inputs and privileged role IDs', () => {
  for (const id of [moderatorId, guildId, vietnamese.id, 'other'])
    assert.throws(() => changes('md:activities:v1', [id], new Set()));
  assert.throws(() => changes('md:languages:v1', [], new Set()));
  assert.throws(() => changes('__proto__', [], new Set()));
  assert.throws(() => changes('md:activities:v1', [first.id, first.id], new Set()));
});
test('role and channel permission changes fail closed', () => {
  checkRoleSet(guild, base(), []);
  for (const change of [{ editable:false },{ managed:true },{ mentionable:true },{ name:'Staff' },{ permissions:{bitfield:8n} }]) {
    const roles = base();
    Object.assign(roles.get(first.id), change);
    assert.throws(() => checkRoleSet(guild, roles, []));
  }
  const cache = new Map([[first.id,{allow:{bitfield:1024n}}]]);
  assert.throws(() => checkRoleSet(guild, base(), [{permissionOverwrites:{cache}}]));
});
