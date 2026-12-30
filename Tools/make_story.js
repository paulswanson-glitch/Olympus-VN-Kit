// Writes "The Midnight Platform" as a TheWriteTool story, with TheWriteTool's own code, so it opens there like any other.
// Run with TheWriteTool's Electron as Node:
//   set ELECTRON_RUN_AS_NODE=1 && K:\TheWriteTool\node_modules\electron\dist\electron.exe Tools\make_story.js
// It will not write over a story that is there.
const fs = require('fs');
const path = require('path');
const TWT = 'K:/TheWriteTool/';
const db = require(TWT + 'db.js');
const entities = require(TWT + 'entities.js');
const images = require(TWT + 'images.js');
const root = path.join(__dirname, '..');
const file = path.join(root, 'Assets', 'Story', 'The Midnight Platform.twt');
if (fs.existsSync(file)) { console.log('There already: ' + file); process.exit(0); }

const story = db.createStory(file, 'The Midnight Platform');
db.setStoryValue(story, 'kind', 'branching');
const add = (type, title, fields) => entities.update(story, type, { ...entities.create(story, type, title), ...fields }).id;

add('character', 'Maya', { role: 'Protagonist', description: 'Anxious, observant.' });
add('character', 'Julian', { role: 'Station attendant', description: 'Calm, slightly mysterious station attendant.' });
add('character', 'Intercom', { role: 'Intercom voice', description: '' });
add('prop', 'Thermos', { description: 'Coffee, from the booth. Black, no sugar.' });
const picture = images.addImage(story, { bytes: fs.readFileSync(path.join(root, 'Assets', 'Pictures', 'Rainy Platform.png')), mime: 'image/png', name: 'Rainy Platform.png', width: 1920, height: 1080 });
const background = JSON.stringify({ image: picture.id, name: 'rainy_platform' });

const cards = [
  ['The Midnight Platform', 60, 220, [
    'The rain hits the tin roof of the platform in a steady, heavy rhythm. It is 11:58 PM.',
    'The last train into the city was supposed to arrive ten minutes ago.',
    'Maya: Did I read the timetable wrong? No... it definitely said 11:48.',
    'Intercom: "Attention passengers. The 11:48 express is... delayed. Indefinitely."',
    "Maya: Indefinitely? You can't just say indefinitely at midnight!",
    "Julian: They can when the track ahead is flooded. Though I'll admit, the announcer has a flair for the dramatic.",
    "Maya: Oh! Sorry, I didn't see you standing there. Do you work for the line?",
    'Julian: In a manner of speaking. I keep the lights on when the trains stop running.',
    "Julian: You look like you've had a long night. Coffee? There's a thermos in the booth.",
  ]],
  ['Yes, Please', 340, 90, [
    'Maya: Yes, please. My hands are completely numb.',
    "Julian: Good choice. Black, no sugar\u2014hope you don't mind. It's the only thing keeping me awake.",
  ]],
  ['No Thanks', 340, 350, [
    "Maya: No thanks, I'll just wait out here. I don't want to miss the train if it shows up.",
    "Julian: Suit yourself. Though I promise you, you'll hear it long before you see it.",
  ]],
  ['Right On Time', 620, 220, [
    'The wind picks up, rattling the loose metal sign above the benches.',
    "Maya: So... how long have you worked at this station? I take this route every day, and I've never seen you.",
    "Julian: That's because I only take the midnight shift. Most people are smart enough to be in bed by then.",
    'Maya: Wait\u2014did you hear that?',
    'Julian: Right on time. Looks like the flood cleared up faster than expected.',
    'A blinding beam of light sweeps across the wet concrete as the train screeches to a halt.',
    'Maya: Thank goodness. Hey\u2014thanks for keeping me company, Julian.',
    'Julian: Anytime. Just try not to miss the 11:48 tomorrow.',
    'The doors hiss open, and Maya steps inside, leaving the rain\u2014and the strange attendant\u2014behind on the empty platform.',
  ]],
];
const ids = cards.map(([title, x, y, lines]) => add('passage', title, { body: lines.join('\n'), map_pos: JSON.stringify({ x, y }), background, choices: '[]' }));
const lead = (from, choices) => entities.update(story, 'passage', { ...entities.get(story, 'passage', ids[from]), choices: JSON.stringify(choices) });
lead(0, [{ text: "Yes, please. I'd really appreciate that.", target: ids[1] }, { text: "No thanks, I'll just wait out here.", target: ids[2] }]);
lead(1, [{ text: '', target: ids[3] }]); // no words: the story goes on by itself
lead(2, [{ text: '', target: ids[3] }]);
db.setStoryMeta(story, { start_passage: String(ids[0]) });
story.close();
console.log('Written: ' + file);
