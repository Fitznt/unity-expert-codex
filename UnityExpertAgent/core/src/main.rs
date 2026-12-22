mod assets;
mod context;
mod dependencies;
mod design;
mod lookup;

use clap::{Parser, Subcommand};
use std::path::PathBuf;
use std::process::ExitCode;

#[derive(Parser)]
#[command(version, about)]
struct Cli {
    #[command(subcommand)]
    command: Command,
}

#[derive(Subcommand)]
enum Command {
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
