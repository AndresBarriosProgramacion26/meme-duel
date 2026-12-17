import { MessageFlags, PermissionFlagsBits as P } from 'discord.js';

// Public Meme Duel channels only. Never infer write access from a channel's name.
const guild = '1583004490683129859';
const general = '1583006138658594856';
const playtest = '1583006167532306483';
const languages = [
  '1583007321511038976', '1583007351001063515', '1583007380701052948',
  '1583007411730518137', '1583007443905155302', '1583007473105772564',
  '1583007543989641316', '1583007585013997618', '1583007614478843965',
  '1583007643843305665', '1583007674814177451',
];
const chats = new Set([general, playtest, ...languages]);
const modes = {
  casual: ['Friendly duel', 'Đấu giao hữu'],
  learn: ['Learn together', 'Tập chơi cùng nhau'],
  test: ['LAN playtest', 'Kiểm thử LAN'],
};
const durations = [1, 6, 24, 72];
const times = [0, 15, 30, 60];

const describe = (description, vi) => ({ description, description_localizations: { vi } });
const choice = (value, name, vi) => ({ value, name, name_localizations: { vi } });
export const commands = [
  {
    name: 'poll', ...describe('Run a community poll with two to four choices', 'Mở bình chọn với hai đến bốn phương án'),
    default_member_permissions: P.SendPolls.toString(),
    options: [
      { type: 3, name: 'question', required: true, max_length: 180,
        ...describe('Plain text question, no links or mentions', 'Câu hỏi, không chèn liên kết hay nhắc tên') },
      ...['a', 'b', 'c', 'd'].map((name, i) => ({
        type: 3, name, required: i < 2, max_length: 55,
        ...describe('Choice ' + (i + 1), 'Phương án ' + (i + 1)),
      })),
      { type: 4, name: 'hours', ...describe('Duration in hours, default 24', 'Thời lượng tính bằng giờ, mặc định 24'),
        choices: durations.map(h => choice(h, h + (h === 1 ? ' hour' : ' hours'), h + ' giờ')) },
    ],
  },
  {
    name: 'duel', ...describe('Look for a Meme Duel opponent on your LAN', 'Tìm bạn chơi Meme Duel cùng mạng LAN'),
    options: [
      { type: 3, name: 'mode', ...describe('Type of match', 'Kiểu trận đấu'),
        choices: Object.entries(modes).map(([id, [en, vi]]) => choice(id, en, vi)) },
      { type: 4, name: 'when', ...describe('When to play', 'Thời gian bắt đầu'),
        choices: times.map(t => t ? choice(t, 'In ' + t + ' min', 'Sau ' + t + ' phút') : choice(0, 'Now', 'Ngay bây giờ')) },
    ],
  },
  { name: 'server', ...describe('Find public channels, the game and contributor links', 'Tìm kênh công khai, bản chơi và nơi đóng góp') },
];

// Restrict bot-authored polls to plain text. Exclude dots, slashes, colons,
// control characters, mentions, custom emoji and Discord formatting.
function plain(value, max) {
  if (typeof value !== 'string' || value.length > max) return null;
  const s = value.normalize('NFKC').trim().replace(/ +/g, ' ');
  if (s.length > max || !/[\p{L}\p{N}]/u.test(s) || /\p{N}{8}/u.test(s)) return null;
  return /^[\p{L}\p{M}\p{N} ,!?'’()+%¿¡、—–-]+$/u.test(s) ? s : null;
}

function poll(options) {
  const question = plain(options.getString('question'), 180);
  const answers = ['a', 'b', 'c', 'd'].map(n => options.getString(n));
  const duration = options.getInteger('hours') ?? 24;
  if (!question || answers[0] == null || answers[1] == null || !durations.includes(duration)) return null;
  const values = answers.filter(s => s != null).map(s => plain(s, 55));
  if (values.includes(null) || new Set(values.map(s => s.toLowerCase())).size !== values.length) return null;
  return { poll: { question: { text: question }, answers: values.map(text => ({ text })), duration, allowMultiselect: false } };
}

function duel(options, vi) {
  const mode = options.getString('mode') ?? 'casual';
  const minutes = options.getInteger('when') ?? 0;
  if (!Object.hasOwn(modes, mode) || !times.includes(minutes)) return null;
  const start = Math.floor(Date.now() / 1000) + minutes * 60;
  const time = minutes ? '<t:' + start + ':t>' : (vi ? 'Ngay bây giờ' : 'Now');
  const invitation = vi
    ? 'Tìm bạn chơi cùng mạng LAN, cùng bản Windows. Trả lời tại đây để tham gia. Chỉ gửi lời mời qua tin nhắn riêng. Đừng đăng IP hay mã phòng.'
    : 'Looking for a player on the same LAN and Windows build. Reply here to join. Share the invite privately. Keep IPs and room codes out of chat.';
  return { content: '**' + modes[mode][vi ? 1 : 0] + '** · ' + time + '\n' + invitation };
}

function directory(vi) {
  return [
    '**Meme Duel** · https://jamesteven404.github.io/meme-duel/',
    (vi ? 'Bắt đầu và tải game' : 'Get started and download') + ' · <#1583004492238946426> <#1583006093733273652>',
    (vi ? 'Hỏi luật và thử LAN' : 'Rules and LAN testing') + ' · <#' + general + '> <#' + playtest + '>',
    (vi ? 'Báo lỗi và đề xuất thẻ' : 'Report bugs and suggest cards') + ' · <#1583006198146277426> <#1583006225199538277>',
    (vi ? 'Đóng góp' : 'Contribute') + ' · <#1583006283471003809> <https://github.com/JameSteven404/meme-duel/issues>',
    (vi ? 'Kênh ngôn ngữ' : 'Language chats') + ' · ' + languages.map(id => '<#' + id + '>').join(' '),
  ].join('\n');
}

// Reserve before the first await so simultaneous invocations cannot both post.
// Per-channel throttling bounds the number of active per-user entries.
const until = new Map();
export async function handle(interaction) {
  const { commandName: name, guildId, channelId, options, memberPermissions, appPermissions, user } = interaction;
  if (!commands.some(command => command.name === name)) return false;
  const vi = interaction.locale === 'vi';
  const allowedMentions = { parse: [] };
  const privateReply = async content => {
    await interaction.reply({ content, flags: MessageFlags.Ephemeral, allowedMentions });
    return true;
  };
  if (guildId !== guild || !user?.id || user.bot) {
    return privateReply(vi ? 'Chỉ dành cho thành viên Meme Duel.' : 'For Meme Duel members only.');
  }
  if (name === 'server') return privateReply(directory(vi));
  if (!chats.has(channelId)) {
    return privateReply(vi ? 'Hãy dùng lệnh ở general, playtest hoặc kênh ngôn ngữ.' : 'Use general, playtest or a language chat.');
  }
  const canPost = p => p?.has(P.SendMessages) && (name !== 'poll' || p.has(P.SendPolls));
  if (!canPost(memberPermissions) || !canPost(appPermissions)) {
    return privateReply(vi ? 'Bạn hoặc bot thiếu quyền gửi tin hay mở bình chọn trong kênh này.'
      : 'You or the bot lack permission to post messages or polls in this channel.');
  }
  const payload = name === 'poll' ? poll(options) : duel(options, vi);
  if (!payload) {
    return privateReply(vi ? 'Kiểm tra lựa chọn. Bình chọn cần các đáp án khác nhau. Không dùng liên kết, IP, dấu chấm hoặc ký hiệu nhắc tên.'
      : 'Check the choices. Poll answers must be distinct. Avoid links, IPs, periods and mentions.');
  }
  const now = Date.now();
  for (const [key, expiry] of until) if (expiry <= now) until.delete(key);
  const userKey = name + '/user/' + user.id;
  const roomKey = name + '/channel/' + channelId;
  const delay = Math.max(until.get(userKey) ?? 0, until.get(roomKey) ?? 0) - now;
  if (delay > 0) {
    const seconds = Math.ceil(delay / 1000);
    return privateReply(vi ? 'Thử lại sau ' + seconds + ' giây.' : 'Try again in ' + seconds + ' seconds.');
  }
  const userExpiry = now + (name === 'poll' ? 300_000 : 120_000);
  const roomExpiry = now + (name === 'poll' ? 30_000 : 15_000);
  until.set(userKey, userExpiry);
  until.set(roomKey, roomExpiry);
  try {
    await interaction.reply({ ...payload, allowedMentions });
  } catch (err) {
    if (until.get(userKey) === userExpiry) until.delete(userKey);
    if (until.get(roomKey) === roomExpiry) until.delete(roomKey);
    throw err;
  }
  return true;
}
