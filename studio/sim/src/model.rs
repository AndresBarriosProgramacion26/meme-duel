//! The editor can set only these eleven values. Card IDs, rarity, family,
//! tags, limits, material recipes and links are always read from the catalog.
use meme_duel_core::{Card, Kind, Route, Skill};
use serde::{Deserialize, Deserializer, Serialize};
use serde_json::Value;

#[derive(Serialize)]
pub struct Issue {
    pub field: &'static str,
    pub message: String,
}

impl Issue {
    pub fn new(field: &'static str, message: impl Into<String>) -> Self {
        Self {
            field,
            message: message.into(),
        }
    }
}

#[derive(Default)]
struct Edit(Option<Value>);

// An omitted field inherits the original. Explicit nulls, fractions, arrays
// and mismatched types must produce a field error, not reset the draft.
impl<'de> Deserialize<'de> for Edit {
    fn deserialize<D: Deserializer<'de>>(d: D) -> Result<Self, D::Error> {
        Value::deserialize(d).map(|v| Self(Some(v)))
    }
}

macro_rules! form {
    ($( $key:ident : $t:ty ),+ $(,)?) => {
        #[derive(Default, Deserialize)]
        #[serde(default, deny_unknown_fields)]
        pub struct Draft { $( $key: Edit ),+ }

        #[derive(Serialize, Clone, Debug, PartialEq, Eq)]
        pub struct Fields { $( pub $key: $t ),+ }

        impl Draft {
            pub fn apply(self, base: &Fields, issues: &mut Vec<Issue>) -> Fields {
                let mut result = base.clone();
                $(
                    if let Some(value) = self.$key.0 {
                        match serde_json::from_value::<$t>(value) {
                            Ok(v) => result.$key = v,
                            Err(_) => issues.push(Issue::new(stringify!($key), "Sai kiểu hoặc giá trị nằm ngoài giới hạn.")),
                        }
                    }
                )+
                result
            }
        }
    };
}

form! {
    name: String, kind: Kind, style: String, level: i32, atk: i32, def: i32,
    tuner: bool, scale: i32, skill: String, route: String, theme: String,
}

impl Fields {
    pub fn from_card(c: &Card) -> Self {
        Self {
            name: c.name.clone(),
            kind: c.kind,
            style: c.style.clone(),
            level: c.level,
            atk: c.atk,
            def: c.def,
            tuner: c.tuner,
            scale: c.scale,
            skill: c.skill.key().into(),
            route: format!("{:?}", c.route),
            theme: c.theme.clone(),
        }
    }
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub struct Print {
    pub code: String,
    #[serde(flatten)]
    fields: Fields,
    family_name: String,
    extra: bool,
    speed: i32,
    aim: meme_duel_core::Aim,
    role: &'static str,
    title: &'static str,
    text: String,
    recipe: String,
    route_title: &'static str,
    limit: usize,
    materials: usize,
    arrows: Vec<String>,
}

impl Print {
    pub fn from_card(c: &Card) -> Self {
        Self {
            code: c.code.clone(),
            fields: Fields::from_card(c),
            family_name: c.family_name.clone(),
            extra: c.extra,
            speed: c.speed,
            aim: c.aim,
            role: c.role,
            title: c.title,
            text: c.text.clone(),
            recipe: c.recipe.clone(),
            route_title: c.route.label(),
            limit: c.limit,
            materials: if c.style == "fusion" {
                c.fusion_count()
            } else {
                c.materials
            },
            arrows: c.arrows.clone(),
        }
    }
}

#[derive(Serialize)]
pub struct OptionItem<T> {
    pub id: T,
    label: &'static str,
    text: &'static str,
}

impl From<Skill> for OptionItem<Skill> {
    fn from(id: Skill) -> Self {
        Self {
            id,
            label: id.label(),
            text: id.text(),
        }
    }
}

impl From<Route> for OptionItem<Route> {
    fn from(id: Route) -> Self {
        Self {
            id,
            label: id.label(),
            text: id.text(),
        }
    }
}

#[derive(Serialize)]
pub struct Options {
    pub kinds: Vec<Kind>,
    pub styles: Vec<String>,
    pub themes: Vec<String>,
    pub skills: Vec<OptionItem<Skill>>,
    pub routes: Vec<OptionItem<Route>>,
    pub level: [i32; 2],
    pub atk: [i32; 2],
    pub def: [i32; 2],
    pub scale: [i32; 2],
    pub tuner: bool,
}

#[derive(Serialize)]
pub struct Usage {
    pub id: String,
    pub copies: usize,
    #[serde(skip_serializing_if = "Option::is_none")]
    pub blocked: Option<&'static str>,
}

#[derive(Serialize)]
pub struct Preview {
    pub code: String,
    pub base: Print,
    pub card: Print,
    pub suggested: Fields,
    pub locked: &'static str,
    pub options: Options,
    pub decks: Vec<Usage>,
    pub issues: Vec<Issue>,
    pub warnings: Vec<String>,
    #[serde(skip)]
    pub candidate: Card,
}
