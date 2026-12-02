// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Local HTML shader import: these pages are self-contained Shadertoy/WebGL2 shaders with a
// `const SRC = "..."` GLSL string and <input type="range"> controls. We extract the GLSL and
// the slider→#define mapping and write a native ISF generator, so openVJ's existing ISF
// renderer and parameter UI (including the clip editor sliders) do the work.

use std::collections::BTreeMap;
use std::fs;
use std::path::{Path, PathBuf};

use serde_json::{json, Value};

pub struct ImportedShader {
    pub id: String,
    pub name: String,
    pub inputs: usize,
    pub path: PathBuf,
}

/// Converts an HTML shader file and installs it in the user's openVJ Effects folder.
pub fn install(file: &Path) -> Result<ImportedShader, String> {
    let html = fs::read_to_string(file).map_err(|e| format!("can't read {}: {e}", file.display()))?;
    let stem = file.file_stem().and_then(|s| s.to_str()).unwrap_or("shader");
    let (id, name, isf, inputs) = convert(&html, stem)?;
    let dir = openvj_core::effect_folders::user_dir()
        .ok_or_else(|| "can't find the openVJ effects folder".to_string())?;
    fs::create_dir_all(&dir).map_err(|e| format!("can't create {}: {e}", dir.display()))?;
    let path = dir.join(format!("{id}.fs"));
    fs::write(&path, isf).map_err(|e| format!("can't write {}: {e}", path.display()))?;
    Ok(ImportedShader { id, name, inputs, path })
}

/// (id, display name, ISF text, input count).
pub fn convert(html: &str, stem: &str) -> Result<(String, String, String, usize), String> {
    let Some(mut glsl) = extract_src(html) else {
        let lower = html.to_ascii_lowercase();
        if lower.contains("three.") || lower.contains("<script src=") || lower.contains("import ") {
            return Err(
                "this page is a JavaScript/Three.js app, not a self-contained Shadertoy/WebGL2 shader"
                    .to_string(),
            );
        }
        return Err(
            "no shader source found (const SRC, fragmentShader, or a <script type=\"x-shader/x-fragment\"> block)"
                .to_string(),
        );
    };
    let name = title(html).unwrap_or_else(|| stem.to_string());
    let controls = controls(html);
    let mut inputs = Vec::new();
    for control in &controls {
        let Some(macro_name) = macro_for(&control.id, html, &glsl) else { continue };
        // A preprocessor switch can't be driven by a uniform, so leave its #define alone.
        if preprocessor_uses(&glsl, &macro_name) {
            continue;
        }
        if let Some(input) = input_json(control, &macro_name) {
            remove_define(&mut glsl, &macro_name);
            inputs.push(input);
        }
    }
    let id = format!("html-{}-{:08x}", slug(&name), hash(html.as_bytes()));
    let header = json!({
        "DESCRIPTION": format!("Local HTML shader: {name}"),
        "CREDIT": format!("Imported from {stem}.html"),
        "CATEGORIES": ["Generator"],
        "OPENVJ": { "ID": id, "NAME": name },
        "INPUTS": inputs,
    });
    let isf = format!(
        "/*{}*/\n{}",
        serde_json::to_string_pretty(&header).map_err(|e| e.to_string())?,
        glsl
    );
    Ok((id, name, isf, inputs.len()))
}

#[derive(Clone, Copy, PartialEq)]
enum Kind {
    Range,
    Select,
}

struct Control {
    id: String,
    label: String,
    kind: Kind,
    min: f64,
    max: f64,
    step: f64,
    value: f64,
    options: Vec<(i32, String)>,
}

fn extract_src(html: &str) -> Option<String> {
    for key in [
        "SRC", "FRAGMENT", "fragmentShader", "fragment_shader", "fragmentSource",
        "FRAGMENT_SHADER", "shader", "fs", "frag", "glsl", "code",
    ] {
        let mut from = 0;
        while let Some(offset) = html[from..].find(key) {
            let start = from + offset;
            let rest = &html[start + key.len()..];
            let trimmed = rest.trim_start();
            if let Some(after_eq) = trimmed.strip_prefix('=') {
                let after = after_eq.trim_start();
                if let Some(quote) = after.chars().next()
                    && matches!(quote, '"' | '\'' | '`')
                {
                    let body = &after[1..];
                    if let Some(end) = string_end(body, quote) {
                        let text = decode_js(&body[..end]);
                        if looks_like_glsl(&text) {
                            return Some(text);
                        }
                    }
                }
            }
            from = start + key.len();
        }
    }
    // A GLSL block in the page itself, e.g. <script type="x-shader/x-fragment">.
    for (start, tag) in tags(html, "script") {
        let a = attrs(&tag);
        let ty = a.get("type").map(|s| s.to_ascii_lowercase()).unwrap_or_default();
        let id = a.get("id").map(|s| s.to_ascii_lowercase()).unwrap_or_default();
        if !(ty.contains("x-shader") || ty.contains("glsl") || id.contains("fragment") || id == "shader") {
            continue;
        }
        let rest = &html[start + tag.len()..];
        let close = rest.to_ascii_lowercase().find("</script>").unwrap_or(rest.len());
        let code = rest[..close].trim();
        if looks_like_glsl(code) {
            return Some(code.to_string());
        }
    }
    // Last resort: a <script> that is entirely GLSL (some hand-written demos omit the type).
    for (start, tag) in tags(html, "script") {
        let a = attrs(&tag);
        if a.contains_key("src") {
            continue;
        }
        let rest = &html[start + tag.len()..];
        let close = rest.to_ascii_lowercase().find("</script>").unwrap_or(rest.len());
        let code = rest[..close].trim();
        if looks_like_glsl(code) {
            return Some(code.to_string());
        }
    }
    None
}

fn looks_like_glsl(text: &str) -> bool {
    text.contains("mainImage")
        || text.contains("gl_FragColor")
        || (text.contains("void main") && (text.contains("#version") || text.contains("precision") || text.contains("uniform")))
}

fn string_end(body: &str, quote: char) -> Option<usize> {
    let mut escaped = false;
    for (i, c) in body.char_indices() {
        if escaped {
            escaped = false;
            continue;
        }
        if c == '\\' {
            escaped = true;
        } else if c == quote {
            return Some(i);
        }
    }
    None
}

fn decode_js(body: &str) -> String {
    let mut out = String::with_capacity(body.len());
    let mut chars = body.chars();
    while let Some(c) = chars.next() {
        if c != '\\' {
            out.push(c);
            continue;
        }
        match chars.next() {
            Some('n') => out.push('\n'),
            Some('r') => out.push('\r'),
            Some('t') => out.push('\t'),
            Some('b') => out.push('\u{0008}'),
            Some('f') => out.push('\u{000c}'),
            Some('v') => out.push('\u{000b}'),
            Some('0') => out.push('\0'),
            Some('x') => {
                let mut hex = String::new();
                for _ in 0..2 {
                    if let Some(h) = chars.next() {
                        hex.push(h);
                    }
                }
                if let Ok(v) = u8::from_str_radix(&hex, 16) {
                    out.push(v as char);
                }
            }
            Some('u') => {
                let mut hex = String::new();
                for _ in 0..4 {
                    if let Some(h) = chars.next() {
                        hex.push(h);
                    }
                }
                if let Ok(v) = u32::from_str_radix(&hex, 16)
                    && let Some(ch) = char::from_u32(v)
                {
                    out.push(ch);
                }
            }
            Some(ch) => out.push(ch),
            None => break,
        }
    }
    out
}

fn title(html: &str) -> Option<String> {
    let lower = html.to_ascii_lowercase();
    let start = lower.find("<title")?;
    let open = start + lower[start..].find('>')? + 1;
    let end = lower[open..].find("</title>")? + open;
    let text = strip_tags(&html[open..end]);
    if text.is_empty() { None } else { Some(text) }
}

fn controls(html: &str) -> Vec<Control> {
    let mut out = Vec::new();
    for (start, tag) in tags(html, "input") {
        let attrs = attrs(&tag);
        if !attrs.get("type").is_some_and(|t| t.eq_ignore_ascii_case("range")) {
            continue;
        }
        let Some(id) = attrs.get("id").filter(|s| !s.is_empty()).cloned() else { continue };
        out.push(Control {
            id,
            label: label_before(html, start).unwrap_or_default(),
            kind: Kind::Range,
            min: number(&attrs, "min", 0.0),
            max: number(&attrs, "max", 1.0),
            step: number(&attrs, "step", 1.0),
            value: number(&attrs, "value", 0.0),
            options: Vec::new(),
        });
    }
    for (start, tag) in tags(html, "select") {
        let a = attrs(&tag);
        let Some(id) = a.get("id").filter(|s| !s.is_empty()).cloned() else { continue };
        let open_end = start + tag.len();
        let rest = &html[open_end..];
        let close = rest.to_ascii_lowercase().find("</select>").unwrap_or(rest.len());
        let mut options = Vec::new();
        for (option_start, option) in tags(&rest[..close], "option") {
            let oa = attrs(&option);
            let value = oa.get("value").and_then(|v| v.parse::<i32>().ok()).unwrap_or(options.len() as i32);
            let after = &rest[option_start + option.len()..close];
            let label = strip_tags(&after[..after.to_ascii_lowercase().find("</option>").unwrap_or(after.len())]);
            options.push((value, if label.is_empty() { value.to_string() } else { label }));
        }
        if options.is_empty() {
            continue;
        }
        let selected = a.get("value").and_then(|v| v.parse::<f64>().ok()).unwrap_or(options[0].0 as f64);
        out.push(Control {
            id,
            label: label_before(html, start).unwrap_or_default(),
            kind: Kind::Select,
            min: 0.0,
            max: 0.0,
            step: 0.0,
            value: selected,
            options,
        });
    }
    out
}

fn number(attrs: &BTreeMap<String, String>, key: &str, fallback: f64) -> f64 {
    attrs.get(key).and_then(|v| v.parse::<f64>().ok()).unwrap_or(fallback)
}

fn tags<'a>(html: &'a str, name: &str) -> Vec<(usize, &'a str)> {
    let lower = html.to_ascii_lowercase();
    let needle = format!("<{name}");
    let mut out = Vec::new();
    let mut from = 0;
    while let Some(offset) = lower[from..].find(&needle) {
        let start = from + offset;
        let after = start + needle.len();
        if let Some(c) = lower[after..].chars().next()
            && (c.is_ascii_alphanumeric() || c == '-' || c == '_')
        {
            from = after;
            continue;
        }
        let Some(end) = tag_end(html, after) else { break };
        out.push((start, &html[start..end]));
        from = end;
    }
    out
}

fn tag_end(html: &str, from: usize) -> Option<usize> {
    let mut quote = None;
    for (i, c) in html[from..].char_indices() {
        match quote {
            Some(q) if c == q => quote = None,
            Some(_) => {}
            None if c == '"' || c == '\'' => quote = Some(c),
            None if c == '>' => return Some(from + i + 1),
            None => {}
        }
    }
    None
}

fn attrs(tag: &str) -> BTreeMap<String, String> {
    let mut out = BTreeMap::new();
    let bytes = tag.as_bytes();
    let mut i = 0;
    while i < bytes.len() && bytes[i] != b' ' && bytes[i] != b'\t' && bytes[i] != b'\n' && bytes[i] != b'>' {
        i += 1;
    }
    while i < bytes.len() {
        while i < bytes.len() && (bytes[i] as char).is_whitespace() {
            i += 1;
        }
        if i >= bytes.len() || bytes[i] == b'>' || bytes[i] == b'/' {
            break;
        }
        let name_start = i;
        while i < bytes.len() && !(bytes[i] as char).is_whitespace() && bytes[i] != b'=' && bytes[i] != b'>' && bytes[i] != b'/' {
            i += 1;
        }
        let name = tag[name_start..i].to_ascii_lowercase();
        while i < bytes.len() && (bytes[i] as char).is_whitespace() {
            i += 1;
        }
        if i >= bytes.len() || bytes[i] != b'=' {
            out.insert(name, String::new());
            continue;
        }
        i += 1;
        while i < bytes.len() && (bytes[i] as char).is_whitespace() {
            i += 1;
        }
        if i >= bytes.len() {
            break;
        }
        let value = if bytes[i] == b'"' || bytes[i] == b'\'' {
            let quote = bytes[i] as char;
            i += 1;
            let start = i;
            while i < bytes.len() && bytes[i] as char != quote {
                i += 1;
            }
            let value = tag[start..i].to_string();
            i = (i + 1).min(bytes.len());
            value
        } else {
            let start = i;
            while i < bytes.len() && !(bytes[i] as char).is_whitespace() && bytes[i] != b'>' {
                i += 1;
            }
            tag[start..i].to_string()
        };
        out.insert(name, value);
    }
    out
}

fn label_before(html: &str, at: usize) -> Option<String> {
    let before = &html[..at];
    let label = before.to_ascii_lowercase().rfind("<label")?;
    let open = label + before[label..].find('>')? + 1;
    if open > at {
        return None;
    }
    let text = strip_tags(&before[open..at]);
    if text.is_empty() { None } else { Some(text) }
}

fn strip_tags(text: &str) -> String {
    let mut out = String::new();
    let mut inside = false;
    for c in text.chars() {
        match c {
            '<' => inside = true,
            '>' => inside = false,
            _ if !inside => out.push(c),
            _ => {}
        }
    }
    out.replace("&amp;", "&")
        .replace("&lt;", "<")
        .replace("&gt;", ">")
        .replace("&quot;", "\"")
        .split_whitespace()
        .collect::<Vec<_>>()
        .join(" ")
}

fn macro_for(id: &str, html: &str, glsl: &str) -> Option<String> {
    for needle in [format!("params.{id}"), format!("params[\"{id}\"]"), format!("params['{id}']")] {
        let mut from = 0;
        while let Some(offset) = html[from..].find(&needle) {
            let at = from + offset;
            let start = at.saturating_sub(240);
            if let Some(name) = last_define(&html[start..at]) {
                return Some(name);
            }
            from = at + needle.len();
        }
    }
    let norm = normalize(id);
    for line in glsl.lines() {
        let Some(name) = define_name(line) else { continue };
        let macro_norm = normalize(&name);
        if macro_norm == norm
            || macro_norm.starts_with(&(norm.clone() + "_"))
            || norm.starts_with(&(macro_norm.clone() + "_"))
            || (norm.ends_with('S') && macro_norm.starts_with(&norm[..norm.len() - 1]))
        {
            return Some(name);
        }
    }
    None
}

fn last_define(text: &str) -> Option<String> {
    let at = text.rfind("#define")?;
    define_name(&text[at..])
}

fn define_name(line: &str) -> Option<String> {
    let trimmed = line.trim_start();
    let rest = trimmed.strip_prefix("#define")?.trim_start();
    let name: String = rest.chars().take_while(|c| c.is_ascii_alphanumeric() || *c == '_').collect();
    if name.is_empty() { None } else { Some(name) }
}

fn normalize(name: &str) -> String {
    let mut out = String::new();
    for c in name.chars() {
        if c.is_ascii_alphanumeric() {
            out.push(c.to_ascii_uppercase());
        } else if !out.ends_with('_') {
            out.push('_');
        }
    }
    out.trim_matches('_').to_string()
}

fn preprocessor_uses(glsl: &str, macro_name: &str) -> bool {
    glsl.lines().any(|line| {
        let t = line.trim_start();
        (t.starts_with("#if") || t.starts_with("#elif"))
            && contains_word(t, macro_name)
    })
}

fn contains_word(text: &str, word: &str) -> bool {
    let mut from = 0;
    while let Some(offset) = text[from..].find(word) {
        let at = from + offset;
        let before = text[..at].chars().next_back();
        let after = text[at + word.len()..].chars().next();
        let boundary = |c: Option<char>| c.is_none_or(|c| !(c.is_ascii_alphanumeric() || c == '_'));
        if boundary(before) && boundary(after) {
            return true;
        }
        from = at + word.len();
    }
    false
}

fn remove_define(glsl: &mut String, macro_name: &str) {
    let mut out = String::with_capacity(glsl.len());
    for line in glsl.lines() {
        if define_name(line).as_deref() == Some(macro_name) {
            continue;
        }
        out.push_str(line);
        out.push('\n');
    }
    *glsl = out;
}

fn input_json(control: &Control, macro_name: &str) -> Option<Value> {
    let label = if control.label.is_empty() { macro_name } else { &control.label };
    match control.kind {
        Kind::Range => {
            let integer = control.step >= 1.0
                && control.step.fract().abs() < 1e-9
                && control.min.fract().abs() < 1e-9
                && control.max.fract().abs() < 1e-9
                && control.max >= control.min;
            if integer && (control.max - control.min) / control.step < 128.0 {
                let step = control.step as i32;
                let mut values = Vec::new();
                let mut v = control.min as i32;
                while v <= control.max as i32 {
                    values.push(v);
                    v += step;
                }
                let default = control.value.round() as i32;
                let default = values.iter().copied().min_by_key(|v| (v - default).abs()).unwrap_or(0);
                Some(json!({
                    "NAME": macro_name, "LABEL": label, "TYPE": "long",
                    "DEFAULT": default,
                    "VALUES": values,
                    "LABELS": values.iter().map(|v| v.to_string()).collect::<Vec<_>>(),
                }))
            } else {
                let default = control.value.clamp(control.min, control.max);
                Some(json!({
                    "NAME": macro_name, "LABEL": label, "TYPE": "float",
                    "DEFAULT": default, "MIN": control.min, "MAX": control.max,
                }))
            }
        }
        Kind::Select => {
            let values: Vec<i32> = control.options.iter().map(|(v, _)| *v).collect();
            let labels: Vec<&str> = control.options.iter().map(|(_, l)| l.as_str()).collect();
            let default = control.value.round() as i32;
            let default = values.iter().copied().min_by_key(|v| (v - default).abs()).unwrap_or(values[0]);
            Some(json!({
                "NAME": macro_name, "LABEL": label, "TYPE": "long",
                "DEFAULT": default, "VALUES": values, "LABELS": labels,
            }))
        }
    }
}

fn slug(name: &str) -> String {
    let mut out = String::new();
    for c in name.chars() {
        if c.is_ascii_alphanumeric() {
            out.push(c.to_ascii_lowercase());
        } else if !out.ends_with('-') {
            out.push('-');
        }
        if out.len() >= 40 {
            break;
        }
    }
    let out = out.trim_matches('-').to_string();
    if out.is_empty() { "shader".into() } else { out }
}

fn hash(bytes: &[u8]) -> u32 {
    let mut h = 2_166_136_261u32;
    for b in bytes {
        h ^= *b as u32;
        h = h.wrapping_mul(16_777_619);
    }
    h
}

#[cfg(test)]
mod tests {
    use super::*;

    const HTML: &str = r##"
<!doctype html><html><head><title>Test Rainbow</title></head><body>
<label>speed <input id="speed" type="range" min="0.1" max="5" step="0.01" value="1"></label>
<label>steps <input id="steps" type="range" min="2" max="16" step="1" value="8"></label>
<label>bands <input id="bands" type="range" min="10" max="200" step="1" value="50"></label>
<select id="palette"><option value="0">spectral</option><option value="1">cosine</option></select>
<script>
const SRC = "#define SPEED 1.00\n#define STEPS 8\n#define BAND_SCALE 50.0\n#define PALETTE 0\nvoid mainImage(out vec4 c, in vec2 p) { float x = SPEED; for (int i=0;i<STEPS;i++) x += BAND_SCALE;\n#if PALETTE == 1\n x += 1.0;\n#endif\n c = vec4(x); }";
function defineAll(s) {
  return s.replace(/#define SPEED\s+[0-9.]+/, "#define SPEED " + params.speed.toFixed(2))
          .replace(/#define STEPS\s+\d+/, "#define STEPS " + params.steps)
          .replace(/#define BAND_SCALE\s+[0-9.]+/, "#define BAND_SCALE " + params.bands.toFixed(1))
          .replace(/#define PALETTE\s+\d+/, "#define PALETTE " + params.palette);
}
</script></body></html>"##;

    #[test]
    fn extracts_sliders_and_builds_isf() {
        let (id, name, isf, n) = convert(HTML, "test").unwrap();
        assert!(id.starts_with("html-test-rainbow-"));
        assert_eq!(name, "Test Rainbow");
        assert_eq!(n, 3, "speed, steps and bands become inputs");
        assert!(isf.contains("\"NAME\": \"SPEED\""));
        assert!(isf.contains("\"NAME\": \"STEPS\""));
        assert!(isf.contains("\"NAME\": \"BAND_SCALE\""));
        assert!(!isf.contains("#define SPEED"));
        assert!(!isf.contains("#define STEPS"));
        assert!(!isf.contains("#define BAND_SCALE"));
        // The select drives a preprocessor #if, so it keeps its #define.
        assert!(isf.contains("#define PALETTE 0"));
    }

    #[test]
    fn extracts_inline_script_shader() {
        let html = r##"<title>Inline Shader</title>
<label>gain <input id="gain" type="range" min="0" max="1" step="0.01" value="0.5"></label>
<script type="x-shader/x-fragment">#define GAIN 0.5
void main() { gl_FragColor = vec4(GAIN); }</script>"##;
        let (_, _, isf, n) = convert(html, "inline").unwrap();
        assert_eq!(n, 1);
        assert!(isf.contains("\"NAME\": \"GAIN\""));
        assert!(!isf.contains("#define GAIN"));
        assert!(isf.contains("gl_FragColor"));
    }

    #[test]
    fn explains_threejs_pages() {
        let err = convert("<html><script src=\"three.js\"></script><script>new THREE.Scene()</script></html>", "lights")
            .unwrap_err();
        assert!(err.contains("Three.js"));
    }
}
