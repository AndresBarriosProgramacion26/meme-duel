use meme_duel_core::{catalog, studio, Skill, RULESET};
use meme_duel_studio::{request, MAX_INPUT, MAX_OUTPUT};
use serde_json::{json, Value};

fn run(q: Value) -> Value {
    let out = request(&serde_json::to_vec(&q).unwrap());
    assert!(out.len() <= MAX_OUTPUT);
    serde_json::from_str(&out).unwrap()
}

fn rejected(q: Value, field: &str) {
    let obj = run(q);
    assert_eq!(obj["ok"], false);
    assert!(
        obj["issues"]
            .as_array()
            .unwrap()
            .iter()
            .any(|i| i["field"] == field),
        "{field}: {}",
        obj["issues"]
    );
    assert!(obj.get("before").is_none() && obj.get("after").is_none());
}

#[test]
fn all_933_official_prints_match_the_live_catalog_and_round_trip() {
    let db = catalog();
    let original = serde_json::to_vec(db).unwrap();
    assert_eq!(db.cards.len(), 933);
    assert_eq!(db.decks.len(), 35);
    let mut locks = vec![];
    let mut archive = vec![];
    let mut max_size = 0;
    for c in &db.cards {
        let obj = run(json!({"op":"preview", "code":c.code}));
        max_size = max_size.max(serde_json::to_vec(&obj).unwrap().len());
        assert_eq!(obj["ok"], true, "{} {:?}", c.code, obj["issues"]);
        assert_eq!(obj["ruleset"], RULESET);
        let p = &obj["card"];
        assert!(p == &obj["base"], "print mismatch on {}", c.code);
        let mut copy = c.clone();
        studio::describe(&mut copy);
        assert_eq!(
            serde_json::to_value(&copy).unwrap(),
            serde_json::to_value(c).unwrap()
        );
        let raw = serde_json::to_value(c).unwrap();
        for key in [
            "kind", "style", "level", "atk", "def", "tuner", "scale", "skill", "route", "theme",
            "speed", "aim", "extra", "role", "title", "text", "recipe",
        ] {
            assert_eq!(p[key], raw[key], "{} {key}", c.code);
        }
        assert_eq!(p["code"], c.code);
        assert_eq!(p["name"], c.name);
        assert_eq!(p["familyName"], c.family_name);
        assert_eq!(p["arrows"], raw["original"]["arrows"]);
        assert_eq!(p["limit"], c.limit);
        assert_eq!(
            obj["decks"].as_array().unwrap().is_empty(),
            c.held,
            "{}",
            c.code
        );
        for use_in in obj["decks"].as_array().unwrap() {
            let deck = db.preset(use_in["id"].as_str().unwrap()).unwrap();
            let copies = deck
                .main
                .iter()
                .chain(&deck.extra)
                .filter(|key| **key == c.id)
                .count();
            assert_eq!(use_in["copies"], copies);
            assert!(use_in.get("blocked").is_none(), "{}", c.code);
            assert!(copies > 0);
        }
        let options = &obj["options"];
        for key in ["kind", "style", "theme"] {
            assert!(
                options[format!("{key}s")]
                    .as_array()
                    .unwrap()
                    .contains(&p[key]),
                "{} {key}",
                c.code
            );
        }
        for key in ["skill", "route"] {
            assert!(
                options[format!("{key}s")]
                    .as_array()
                    .unwrap()
                    .iter()
                    .any(|choice| choice["id"] == p[key]),
                "{} {key}",
                c.code
            );
        }
        for key in ["level", "atk", "def", "scale"] {
            let x = p[key].as_i64().unwrap();
            assert!(
                options[key][0].as_i64().unwrap() <= x && x <= options[key][1].as_i64().unwrap(),
                "{} {key}",
                c.code
            );
        }
        if obj["locked"] != "" {
            locks.push(c.code.clone());
        } else {
            assert!(!options["skills"]
                .as_array()
                .unwrap()
                .iter()
                .any(|s| s["id"] == "Archive" || s["id"] == "Rite"));
        }
        if c.skill == Skill::Archive {
            archive.push(c.code.clone());
        }
        let again = run(json!({"op":"preview","code":c.code,"draft":obj["suggested"]}));
        assert!(again == obj, "round trip changed {}", c.code);
    }
    locks.sort();
    archive.sort();
    assert_eq!(archive, ["X1", "X2", "X3", "X4", "X5", "X6"]);
    assert_eq!(
        locks,
        [
            "PK13", "PK14", "PK16", "PK18", "PK22", "PK4", "PK5", "PN25", "Q6", "TG-11", "TG-12",
            "TG-13", "TL-03", "X1", "X2", "X3", "X4", "X5", "X6"
        ]
    );
    assert_eq!(original, serde_json::to_vec(catalog()).unwrap());
    println!(
        "933 round trips, {} read-only prints, max {max_size} bytes",
        locks.len()
    );
}

#[test]
fn fusion_spell_reports_the_blocked_preset_before_simulation() {
    let view = run(json!({"op":"preview","code":"MN15","draft":{"skill":"Merge"}}));
    assert_eq!(view["ok"], true);
    let decks = view["decks"].as_array().unwrap();
    let f1 = decks.iter().find(|d| d["id"] == "f1").unwrap();
    let khoi = decks.iter().find(|d| d["id"] == "khoi").unwrap();
    assert!(f1["blocked"].as_str().unwrap().contains("Dung hợp"));
    assert!(khoi.get("blocked").is_none());
    let rejected = run(json!({
        "op":"simulate","code":"MN15","draft":{"skill":"Merge"},
        "home":"f1","away":"ai-hoi","seed":"0123456789abcdef"
    }));
    assert_eq!(rejected["ok"], false);
    assert_eq!(rejected["issues"][0]["field"], "home");
    assert_eq!(rejected["issues"][0]["message"], f1["blocked"]);
    assert!(rejected.get("before").is_none());
}

#[test]
fn individual_invalid_fields_are_not_implicitly_approved() {
    for (field, value) in [
        ("name", json!("")),
        ("name", json!(" <b>fake</b>")),
        ("name", json!("Mèo Lịch Sự")),
        ("name", json!("abc\u{202e}def")),
        ("name", json!("ơ".repeat(81))),
        ("name", json!("Mèo\nMèo")),
        ("name", json!(" Mèo ")),
        ("atk", json!(-1)),
        ("def", json!(4001)),
        ("atk", json!(4294967296_u64)),
        ("atk", json!(1.5)),
        ("def", json!("2000")),
        ("kind", json!("extra")),
        ("style", json!("link")),
        ("level", json!(0)),
        ("level", json!(9)),
        ("scale", json!(9)),
        ("scale", json!(null)),
        ("theme", json!("elsewhere")),
        ("tuner", json!(1)),
        ("skill", json!("Archive")),
        ("skill", json!("Rite")),
        ("skill", json!("Counter")),
        ("route", json!("Hand")),
        ("skill", json!({"action":"draw"})),
        ("route", json!(["Base"])),
    ] {
        let patch = json!({ (field):value });
        let q = json!({"op":"preview","code":"MM-01","draft":patch});
        rejected(q.clone(), field);
        let proposal = run(q);
        assert_eq!(
            run(json!({"op":"validate","code":"MM-01","draft":proposal["suggested"]}))["ok"],
            true
        );
    }
    for code in [
        "X1", "X6", "PK13", "PK18", "PK16", "TG-13", "TL-03", "PN25", "Q6",
    ] {
        rejected(
            json!({"op":"preview","code":code,"draft":{"name":"Lá nháp"}}),
            "code",
        );
    }
    let link = catalog().cards.iter().find(|c| c.is_link()).unwrap();
    for (k, v) in [
        ("kind", json!("spell")),
        ("level", json!(link.level + 1)),
        ("def", json!(1)),
        ("scale", json!(1)),
        ("tuner", json!(true)),
        ("style", json!("fusion")),
    ] {
        rejected(json!({"op":"preview","code":link.code,"draft":{(k):v}}), k);
    }
    let original = run(json!({"op":"preview","code":"MM-01"}));
    let draft = json!({"kind":"trap","style":"counter","level":0,"atk":0,"def":0,"tuner":false,"scale":0,"skill":"Counter","route":"Hand"});
    let trap = run(json!({"op":"preview","code":"MM-01","draft":draft}));
    assert_eq!(trap["ok"], true);
    assert_eq!(trap["card"]["speed"], 3);
    assert_eq!(trap["card"]["kind"], "trap");
    assert!(trap["base"] == original["base"]);
    assert_eq!(
        trap["card"]["text"]
            .as_str()
            .unwrap()
            .matches("từ tay")
            .count(),
        1
    );
}

#[test]
fn input_is_bounded_and_cannot_supply_rules_decks_or_native_commands() {
    let huge = vec![b' '; MAX_INPUT + 1];
    for raw in [
        &b""[..],
        &[0xff],
        &huge,
        br#"{}"#,
        br#"[]"#,
        br#"{"op":"preview","code":"MM-01","code":"X1"}"#,
        br#"{"op":"preview","code":"MM-01","draft":{"atk":1,"atk":2}}"#,
    ] {
        let r: Value = serde_json::from_str(&request(raw)).unwrap();
        assert_eq!(r["ok"], false);
    }
    rejected(json!({"op":"preview","code":"MM"}), "code");
    rejected(json!({"op":"preview","code":"meo-ha"}), "code");
    rejected(
        json!({"op":"preview","code":"MM-01","seed":"0123456789abcdef"}),
        "request",
    );
    rejected(json!({"op":"play","code":"MM-01"}), "request");
    for key in [
        "id",
        "code",
        "limit",
        "family",
        "materials",
        "arrows",
        "text",
        "recipe",
        "script",
        "eval",
        "source",
        "original",
        "__proto__",
    ] {
        rejected(
            json!({"op":"preview","code":"MM-01","draft":{(key):"bad"}}),
            "request",
        );
    }
    let valid = json!({"op":"simulate","code":"MM-01","home":"meo","away":"ai-hoi","seed":"0123456789abcdef"});
    for (k, v) in [
        ("home", json!("ai-hoi")),
        ("home", json!("bad")),
        ("away", json!("bad")),
        ("seed", json!("+123456789abcdef")),
        ("seed", json!("1")),
        ("seed", json!("1234567890abcdef0")),
        ("pairs", json!(-1)),
        ("pairs", json!(0)),
        ("pairs", json!(17)),
        ("bot", json!(-1)),
        ("bot", json!(4)),
    ] {
        let mut bad = valid.clone();
        bad[k] = v;
        rejected(bad, k);
    }
    rejected(
        json!({"op":"simulate","code":"X4","home":"phong-an","away":"ai-hoi","seed":"0123456789abcdef"}),
        "code",
    );
}
