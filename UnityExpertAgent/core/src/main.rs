mod assets;
mod context;
mod csharp;
mod dependencies;
mod design;
mod knowledge;
mod lookup;
mod mcp;
mod reports;

use clap::{Parser, Subcommand};
use std::path::PathBuf;
use std::process::ExitCode;

#[derive(Parser)]
#[command(
    version,
    about,
    after_help = "Unity Expert for Codex by Fitznt\nhttps://github.com/Fitznt/unity-expert-codex\nSee LICENSE for free redistribution, attribution and resale terms."
)]
struct Cli {
    #[command(subcommand)]
    command: Command,
}

#[derive(Subcommand)]
enum Command {
    /// Serve read-only tools for a single Unity project over MCP stdio.
    Mcp { project: PathBuf },
    /// Find a Unity decision, validation step and related observations by keyword or ID.
    Topic {
        #[arg(required = true)]
        query: Vec<String>,
        #[arg(long, default_value_t = 5)]
        limit: usize,
    },
    /// Explore a design problem, contrasting precedents and a playtest. Omit query for the index.
    Design {
        query: Vec<String>,
        #[arg(long)]
        project: Option<PathBuf>,
        #[arg(long, conflicts_with = "project")]
        profile: Option<PathBuf>,
        #[arg(long, default_value_t = 2)]
        limit: usize,
    },
    /// Search sourced game references using tags, an exact title, or no arguments to list.
    Games {
        query: Vec<String>,
        #[arg(long)]
        game: Option<String>,
        #[arg(long)]
        project: Option<PathBuf>,
        #[arg(long, conflicts_with = "project")]
        profile: Option<PathBuf>,
        #[arg(long, default_value_t = 3)]
        limit: usize,
    },
    /// Find potential per-frame C# costs, with source locations and suggested checks.
    Csharp {
        project: PathBuf,
        #[arg(long)]
        file: Option<PathBuf>,
        #[arg(long, default_value_t = 50)]
        limit: usize,
    },
    /// Read the Editor plugin's most recent hierarchy snapshot.
    Editor { project: PathBuf },
    /// Analyze Play Mode intervals and optional GC counters from the Editor plugin.
    Performance {
        project: PathBuf,
        #[arg(long, default_value_t = 60)]
        fps: u32,
    },
    /// Search matching Unity Editor XML or an installed package manual.
    Lookup {
        project: PathBuf,
        term: String,
        /// Explicit Managed folder under the matching Editor version.
        #[arg(long)]
        managed: Option<PathBuf>,
        /// Search the installed package's Documentation~ folder.
        #[arg(long, conflicts_with = "managed")]
        package: Option<String>,
        #[arg(long, default_value_t = 6)]
        limit: usize,
    },
    /// Report the Unity Editor patch and locally resolved packages as JSON.
    ProjectContext {
        #[arg(default_value = ".")]
        project: PathBuf,
        /// Inspect a package ID. Repeat to select more packages.
        #[arg(long = "package", value_name = "ID")]
        packages: Vec<String>,
        /// Show all packages (the default).
        #[arg(long, conflicts_with = "packages")]
        list: bool,
    },
    /// Sample authored scenes, material colors, UI assets and Input Actions as JSON.
    DesignProfile {
        project: PathBuf,
        /// Limit the scene and material sample to one scene, e.g. Assets/Scenes/Main.unity.
        #[arg(long)]
        scene: Option<PathBuf>,
    },
    /// Follow serialized Unity GUID references inside Assets and print a JSON graph.
    Dependencies {
        project: PathBuf,
        /// Start from a Unity YAML file, e.g. Assets/Scenes/Main.unity.
        #[arg(long)]
        asset: PathBuf,
        /// Number of edges to follow. Use 1 for direct references.
        #[arg(long, default_value_t = 3, value_parser = clap::value_parser!(u8).range(1..=16))]
        depth: u8,
        /// Resolve external GUIDs in version-matched registry and built-in packages.
        #[arg(long)]
        packages: bool,
    },
}

fn run(command: Command) -> Result<ExitCode, String> {
    let report = match command {
        Command::Mcp { project } => {
            mcp::serve(&project)?;
            return Ok(ExitCode::SUCCESS);
        }
        Command::Topic { query, limit } => knowledge::topics(&query.join(" "), limit)?,
        Command::Design {
            query,
            profile,
            project,
            limit,
        } => {
            let path = if let Some(project) = project {
                knowledge::project_profile(&project)?
            } else {
                profile
            };
            knowledge::design_review(&query.join(" "), path.as_deref(), limit)?
        }
        Command::Games {
            query,
            game,
            profile,
            project,
            limit,
        } => {
            let path = if let Some(project) = project {
                knowledge::project_profile(&project)?
            } else {
                profile
            };
            knowledge::games(&query.join(" "), game.as_deref(), path.as_deref(), limit)?
        }
        Command::Csharp {
            project,
            file,
            limit,
        } => csharp::analyze(&project, file.as_deref(), limit)?,
        Command::Editor { project } => reports::editor(&project)?,
        Command::Performance { project, fps } => reports::performance(&project, fps)?,
        Command::Lookup {
            project,
            term,
            managed,
            package,
            limit,
        } => {
            let (output, found) = lookup::search(
                &project,
                &term,
                managed.as_deref(),
                package.as_deref(),
                limit,
            )?;
            print!("{output}");
            return Ok(if found {
                ExitCode::SUCCESS
            } else {
                ExitCode::FAILURE
            });
        }
        Command::ProjectContext {
            project, packages, ..
        } => context::snapshot(&project, &packages)?,
        Command::DesignProfile { project, scene } => design::profile(&project, scene.as_deref())?,
        Command::Dependencies {
            project,
            asset,
            depth,
            packages,
        } => dependencies::inspect(&project, &asset, depth, packages)?,
    };
    println!("{report}");
    Ok(ExitCode::SUCCESS)
}

fn main() -> ExitCode {
    run(Cli::parse().command).unwrap_or_else(|message| {
        eprintln!("{message}");
        ExitCode::FAILURE
    })
}
