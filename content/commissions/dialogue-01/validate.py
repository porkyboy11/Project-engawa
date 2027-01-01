"""Validate the commissioned dialogue data and optionally write a Markdown report."""
import argparse
from collections import Counter, defaultdict
from difflib import SequenceMatcher
import json
import math
from pathlib import Path
import re
import sys
import unicodedata


ROOT = Path(__file__).resolve().parent
SLUG = re.compile(r'[a-z][a-z0-9]*(?:_[a-z0-9]+)*\Z')
EVENT = re.compile(r'[a-z][a-z0-9]*(?:\.[a-z][a-z0-9_]*)+\Z')
PLACEHOLDER = re.compile(r'\{([a-z][a-z0-9_]*)\}')
LIMITS = dict(ambient=55, exchange=69, player_response=179, thought=55)
STATUSES = ('current_candidate', 'future')
COLLECTIONS = (
    'everyday_greetings', 'physical_needs', 'physical_objects', 'household_conversations',
    'family_conversations', 'public_encounters', 'weather_and_time', 'environmental_observations',
    'leisure_and_interests', 'player_conversation', 'invitations_and_refusals', 'companionship',
    'borrowing_and_ownership', 'shopping_and_local_services', 'employment',
    'friendship_and_familiarity', 'quiet_emotional_moments',
)
FUTURE_RELATIONSHIPS = {'stranger', 'acquaintance', 'friend', 'close_friend', 'colleague'}
FUTURE_COLLECTIONS = {'shopping_and_local_services', 'employment', 'friendship_and_familiarity'}
REPORT_SAMPLES = (
    'object_missing_cup_002', 'household_kitchen_share_003', 'family_sibling_adult_001',
    'player_topic_how_are_you_fine_004', 'companion_handhold_decline_preference_001',
    'friendship_friend_reconcile_002',
)


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f'duplicate JSON property {key!r}')
        result[key] = value
    return result


def reject_constant(value):
    raise ValueError(f'non-JSON number {value}')


def parse(text):
    return json.loads(text, object_pairs_hook=unique_object, parse_constant=reject_constant)


def strings(value):
    return isinstance(value, list) and all(isinstance(item, str) for item in value) and len(set(value)) == len(value)


def normalise(text):
    text = unicodedata.normalize('NFKC', text.casefold()).replace('’', "'").replace("'", '')
    return ' '.join(re.findall(r'\w+', text))


class Review:
    def __init__(self):
        self.errors = []
        self.lengths = []
        self.entries = []
        self.ids = set()
        self.schema = self.load('schema.json')
        self.events = self.load('events.json')
        self.facts = self.load('conditions.json')
        self.placeholders = self.load('placeholders.json')
        self.manifest = self.load('manifest.json')

    def load(self, name):
        try:
            value = parse((ROOT / name).read_text(encoding='utf-8'))
            if not isinstance(value, dict):
                raise ValueError('expected a JSON object')
            return value
        except (OSError, ValueError) as error:
            self.errors.append(f'{name}: {error}')
            return {}

    def check(self, condition, where, note):
        if not condition:
            self.errors.append(f'{where}: {note}')
        return condition

    def check_entry(self, row, where, collection):
        fields = set(self.schema['required'])
        if not self.check(isinstance(row, dict) and row.keys() == fields, where, 'missing or unexpected entry fields'):
            return
        props = self.schema['properties']
        for key in ('event', 'format', 'voice', 'status', 'relationship', 'id', 'cooldown_group'):
            if not self.check(isinstance(row[key], str), where, f'{key} must be a string'):
                return
            if 'enum' in props[key]:
                self.check(row[key] in props[key]['enum'], where, f'invalid {key}: {row[key]}')
        for key in ('speaker_stages', 'listener_stages', 'requires', 'excludes', 'tags'):
            if not self.check(strings(row[key]), where, f'{key} must be a duplicate-free array of strings'):
                return
        stages = set(self.schema['$defs']['stage']['enum'])
        self.check(bool(row['speaker_stages']) and set(row['speaker_stages']) <= stages, where, 'invalid speaker stages')
        self.check(set(row['listener_stages']) <= stages, where, 'invalid listener stages')
        self.check(bool(SLUG.fullmatch(row['id'])) and row['id'] not in self.ids, where, f"invalid or duplicate ID {row['id']}")
        self.ids.add(row['id'])
        self.check(bool(SLUG.fullmatch(row['cooldown_group'])) and all(SLUG.fullmatch(tag) for tag in row['tags']),
                   where, 'invalid cooldown group or tag')
        weight = row['weight']
        self.check(type(weight) in (int, float) and weight > 0 and (type(weight) is int or math.isfinite(weight)),
                   where, 'weight must be a finite positive number')
        event = self.events.get(row['event'])
        if not self.check(isinstance(event, dict) and bool(EVENT.fullmatch(row['event'])), where, 'unrecognised event'):
            return
        form, relation, status = (row[key] for key in ('format', 'relationship', 'status'))
        requires, excludes = set(row['requires']), set(row['excludes'])
        self.check(event['collection'] == collection and form in event['formats'], where, 'event does not support this collection or format')
        self.check(relation == event['relationship'], where, 'missing or incorrect directional relationship')
        self.check(row['cooldown_group'] == event['cooldown_group'], where, 'wrong semantic cooldown group for event')
        self.check(set(event['requires']) <= requires and set(event['excludes']) <= excludes, where, 'missing event conditions/exclusions')
        unknown = (requires | excludes) - self.facts.keys()
        self.check(not unknown, where, f'unrecognised conditions: {sorted(unknown)}')
        self.check(not requires & excludes, where, 'same fact required and excluded')
        needs_future = (collection in FUTURE_COLLECTIONS or relation in FUTURE_RELATIONSHIPS or
                        any(self.facts[key]['status'] == 'future' for key in (requires | excludes) - unknown))
        self.check((status == 'future') == needs_future, where, 'status must match the declared dependencies')
        addressed = bool(row['listener_stages'])
        self.check(addressed or (form not in ('exchange', 'player_response') and relation == 'any'), where, 'missing listener stages')
        self.check(not addressed or 'local_awake_pair' in requires, where, 'addressed dialogue must require a local awake pair')
        self.check(form != 'thought' or not addressed, where, 'a private thought cannot have a listener')
        self.check(relation != 'partner' or (set(row['speaker_stages'] + row['listener_stages']) <= {'adult', 'elder'}),
                   where, 'partner dialogue requires adult/elder participants')
        if relation in ('caregiver', 'dependant'):
            care, dependent = row['speaker_stages'], row['listener_stages']
            if relation == 'dependant':
                care, dependent = dependent, care
            self.check(set(care) <= {'adult', 'elder'} and set(dependent) <= {'child', 'teen'}, where, 'invalid caregiver/dependant stages')
        lines = row['lines']
        if not self.check(isinstance(lines, list) and (2 <= len(lines) <= 4 if form == 'exchange' else len(lines) == 1),
                          where, 'incorrect number of lines for format'):
            return
        self.check(len(lines) < 3 or (status == 'future' and 'multi_turn_support' in requires), where, 'extended exchange must be future multi-turn')
        for index, line in enumerate(lines):
            if not self.check(isinstance(line, dict) and line.keys() == {'speaker', 'text'} and
                              isinstance(line['text'], str) and bool(line['text'].strip()), where, 'invalid or empty dialogue line'):
                return
            expected = 'other' if index % 2 else 'self'
            allowed = props['lines']['items']['properties']['speaker']['enum']
            self.check(line['speaker'] in allowed and line['speaker'] == expected, where, f'invalid speaker or exchange order; expected {expected}')
            text = line['text']
            self.check(all(character.isprintable() for character in text), where, 'non-printing character in dialogue')
            self.check(not re.search(r'[{}]', PLACEHOLDER.sub('', text)), where, 'malformed placeholder')
            for token in PLACEHOLDER.findall(text):
                binding = self.placeholders.get(token)
                self.check(binding is not None, where, f'unrecognised placeholder {{{token}}}')
                if binding:
                    self.check(set(binding['required_facts']) <= requires, where, f'missing facts for {{{token}}}')
            rendered = PLACEHOLDER.sub(lambda match: self.placeholders.get(match[1], {}).get('sample', match[0]), text)
            if len(rendered) > LIMITS.get(form, 0):
                self.lengths.append(f"{row['id']} line {index + 1}: {len(rendered)} characters")
        self.entries.append((collection, row))

    def run(self, through):
        if self.errors:
            return
        for key, fact in self.facts.items():
            self.check(bool(SLUG.fullmatch(key)) and isinstance(fact, dict) and fact.get('status') in STATUSES and
                       isinstance(fact.get('meaning'), str) and bool(fact['meaning'].strip()), 'conditions.json', f'invalid fact {key}')
        for key, binding in self.placeholders.items():
            self.check(isinstance(binding, dict) and bool(SLUG.fullmatch(key)) and
                       all(isinstance(binding.get(field), str) and binding[field].strip() for field in ('binding', 'sample')) and
                       strings(binding.get('required_facts')) and (through < len(COLLECTIONS) or
                       set(binding['required_facts']) <= self.facts.keys()), 'placeholders.json', f'invalid binding {key}')
        if self.errors:
            return
        counts = self.manifest.get('collections')
        if not self.check(self.manifest.get('schema_version') == 1 and isinstance(counts, list) and
                          len(counts) == through, 'manifest.json', 'wrong schema version or collection count'):
            return
        listed = set()
        for number, (collection, descriptor) in enumerate(zip(COLLECTIONS, counts), 1):
            filename = f'{number:02}_{collection}.jsonl'
            if not self.check(isinstance(descriptor, dict) and descriptor.get('number') == number and
                              descriptor.get('collection') == collection and descriptor.get('file') == filename and
                              type(descriptor.get('target')) is int and descriptor['target'] > 0,
                              'manifest.json', f'invalid collection {number}'):
                continue
            listed.add(filename)
            before = len(self.entries)
            try:
                with (ROOT / filename).open(encoding='utf-8') as data:
                    for lineno, text in enumerate(data, 1):
                        where = f'{filename}:{lineno}'
                        try:
                            self.check_entry(parse(text), where, collection)
                        except (TypeError, KeyError, ValueError) as error:
                            self.errors.append(f'{where}: {error}')
            except (OSError, UnicodeError) as error:
                self.errors.append(f'{filename}: {error}')
            actual = len(self.entries) - before
            self.check(actual > 0 and type(descriptor.get('entries')) is int and actual == descriptor['entries'],
                       filename, f"manifest count {descriptor.get('entries')} differs from {actual} valid rows")
        self.check(listed == {file.name for file in ROOT.glob('*.jsonl')}, 'manifest.json', 'unlisted or missing JSONL file')
        used = defaultdict(set)
        for _, row in self.entries:
            used[row['event']].add(row['format'])
        self.check(used.keys() == self.events.keys(), 'events.json', 'unused or missing event catalogue keys')
        for key, event in self.events.items():
            self.check(isinstance(event, dict) and isinstance(event.get('description'), str) and bool(event['description'].strip()) and
                       strings(event.get('formats')) and set(event['formats']) == used[key], 'events.json', f'invalid catalogue record {key}')
        all_facts = {key for _, row in self.entries for key in row['requires'] + row['excludes']}
        # Multi-turn is a reserved, documented condition even in an early batch.
        self.check(all_facts <= self.facts.keys() and self.facts.keys() - all_facts <= {'multi_turn_support'},
                   'conditions.json', 'unused or missing condition catalogue keys')
        if through == len(COLLECTIONS):
            used_placeholders = {token for _, row in self.entries for line in row['lines']
                                 for token in PLACEHOLDER.findall(line['text'])}
            self.check(used_placeholders == self.placeholders.keys(), 'placeholders.json', 'unused or missing placeholder keys')


def duplicate_groups(items):
    groups = defaultdict(list)
    for text, pointer in items:
        groups[text].append(pointer)
    return {text: pointers for text, pointers in groups.items() if len(pointers) > 1}


def near_duplicates(items):
    """Screen all unique normalised lines by length and character overlap before scoring."""
    unique = {}
    for text, pointer in items:
        if len(text) >= 12:
            unique.setdefault(text, pointer)
    sequences = sorted(unique, key=lambda text: (len(text), text))
    counts = {text: Counter(text) for text in sequences}
    for index, left in enumerate(sequences):
        for other in range(index + 1, len(sequences)):
            right = sequences[other]
            total = len(left) + len(right)
            if 2 * len(left) < .87 * total:
                break
            shared = sum(min(count, counts[right][char]) for char, count in counts[left].items())
            if 2 * shared < .87 * total:
                continue
            forward = SequenceMatcher(None, left, right, autojunk=False).ratio()
            backward = SequenceMatcher(None, right, left, autojunk=False).ratio()
            score = max(forward, backward)
            if score >= .87:
                yield score, left, unique[left], right, unique[right]


def report(review):
    entries = [row for _, row in review.entries]
    individual = [(line['text'], f"{row['id']}:{index}") for row in entries for index, line in enumerate(row['lines'], 1)]
    entry_text = [(tuple(line['text'] for line in row['lines']), row['id']) for row in entries]
    normalised = [(normalise(text), pointer) for text, pointer in individual]
    duplicate_sets = {
        'Exact entries': duplicate_groups(entry_text),
        'Normalised entries': duplicate_groups((tuple(map(normalise, texts)), pointer) for texts, pointer in entry_text),
        'Exact individual lines': duplicate_groups(individual),
        'Normalised individual lines': duplicate_groups(normalised),
    }
    near = sorted(near_duplicates(normalised), key=lambda match: (-match[0], match[2], match[4]))
    role_counts = Counter((collection, row['status']) for collection, row in review.entries)
    output = [
        '# Dialogue 01 — quality report', '',
        f'**{len(entries)} entries · {len(individual)} individual lines · {len(review.errors)} structural errors.**', '',
        '## Collections', '', '| Collection | Entries | Target | Current candidates | Future |', '|---|---:|---:|---:|---:|',
    ]
    for descriptor in review.manifest['collections']:
        slug = descriptor['collection']
        current, future = (role_counts[slug, status] for status in STATUSES)
        output.append(f"| {descriptor['number']:02} {slug.replace('_', ' ').title()} | {current + future} | {descriptor['target']} | {current} | {future} |")
    output.append(f"| **Total** | **{len(entries)}** | **{sum(row['target'] for row in review.manifest['collections'])}** | **{sum(row['status'] == STATUSES[0] for row in entries)}** | **{sum(row['status'] == STATUSES[1] for row in entries)}** |")
    props = review.schema['properties']
    for key in ('format', 'voice', 'relationship', 'status'):
        counts = Counter(row[key] for row in entries)
        output += ['', f'## {key.title()}', '', '| Value | Entries |', '|---|---:|']
        output += [f'| `{value}` | {counts[value]} |' for value in props[key]['enum']]
    output += ['', '## Permitted life stages', '', 'An entry may count in more than one stage.', '',
               '| Stage | Speaker | Listener |', '|---|---:|---:|']
    for stage in review.schema['$defs']['stage']['enum']:
        output.append(f"| {stage} | {sum(stage in row['speaker_stages'] for row in entries)} | {sum(stage in row['listener_stages'] for row in entries)} |")
    output += [f"| No listener | — | {sum(not row['listener_stages'] for row in entries)} |", '', '## Repetition and length', '',
               'Counts are groups, with extra occurrences beyond the first. Normalised counts include exact matches.', '',
               '| Duplicate check | Groups | Extra occurrences |', '|---|---:|---:|']
    for label, groups in duplicate_sets.items():
        output.append(f'| {label} | {len(groups)} | {sum(len(pointers) - 1 for pointers in groups.values())} |')
    for label, groups in duplicate_sets.items():
        if groups:
            output += ['', f'**{label}**', '']
            output += [f'- `{text}`: {", ".join(pointers)}' for text, pointers in groups.items()]
    output += ['', f'**Potential near-duplicate line pairs: {len(near)}.** Similarity ≥ 87% after case, punctuation and spacing normalisation; checks span collections. Lines under 12 normalised characters still get exact/normalised checks.', '']
    output += [f'- {score:.0%}: `{left_id}` “{left}” / `{right_id}` “{right}”' for score, left, left_id, right, right_id in near]
    output += ['', f'**Over preferred length: {len(review.lengths)} lines**, measured with sample placeholder values.', '']
    output += [f'- {warning}' for warning in review.lengths]
    output += ['', '## Representative dialogue', '']
    indexed = {row['id']: row for row in entries}
    for entry_id in REPORT_SAMPLES:
        if entry_id in indexed:
            row = indexed[entry_id]
            output.append(f"- `{entry_id}` ({row['status']}): " + ' / '.join(f"“{line['text']}”" for line in row['lines']))
    output += ['', '## Known limitations', '',
               '- This is a first library pass below the aspirational targets. Counts reflect authored variants rather than generated permutations.',
               '- Current candidates need integration and in-context playtesting. Future requirements are explicit proposals; no new state is persisted by this commission.',
               '- String similarity is a review aid. It misses some repeated meanings and can flag deliberately short conversational echoes. Rendering length varies with placeholder values.',
               '- [Representative samples and context checks](review-samples.md) provide a manual review pass across all collections.', '']
    return '\n'.join(output), len(individual), sum(map(len, duplicate_sets.values())), len(near)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--through', type=int, choices=range(1, len(COLLECTIONS) + 1), default=len(COLLECTIONS),
                        help='check a manifest containing the first N collections (authoring only)')
    parser.add_argument('--report', action='store_true', help='regenerate quality-report.md after successful validation')
    args = parser.parse_args()
    review = Review()
    review.run(args.through)
    if review.errors:
        print('\n'.join(review.errors), file=sys.stderr)
        return 1
    markdown, lines, duplicates, near = report(review)
    if args.report:
        (ROOT / 'quality-report.md').write_text(markdown, encoding='utf-8', newline='\n')
    print(f'{len(review.entries)} entries, {lines} individual lines, 0 structural errors; '
          f'{duplicates} duplicate groups across checks, {near} near-duplicate pairs, {len(review.lengths)} length warnings.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
