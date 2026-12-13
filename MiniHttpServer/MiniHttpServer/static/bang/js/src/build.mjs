import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
const directory = new URL('../', import.meta.url);
mkdirSync(directory, { recursive: true });
const pages = { catalog: ['site', 'script'], site: ['site'], auth: ['api', 'auth'], list: ['api', 'list'], editor: ['../../admin/vendor/tinymce/tinymce.min', 'api', 'editor'], profile: ['profile'] };
for (const [page, modules] of Object.entries(pages)) {
    const code = modules.map(name => readFileSync(new URL(name + '.js', import.meta.url), 'utf8'));
    writeFileSync(new URL(page + '.js', directory), code.join('\n;\n'));
}
