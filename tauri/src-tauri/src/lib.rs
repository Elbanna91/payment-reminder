// Payment Reminder (Tauri) — native side.
// Keeps the UI in the webview; this file only does what a webview can't:
// files, tray, autostart, file dialogs, the alert popup window and a steady tick.

use std::{fs, path::PathBuf, time::Duration};

use serde::Serialize;
use tauri::menu::{Menu, MenuItem, PredefinedMenuItem};
use tauri::tray::{MouseButton, MouseButtonState, TrayIconBuilder, TrayIconEvent};
use tauri::{
    AppHandle, Emitter, LogicalSize, Manager, PhysicalPosition, Runtime, WebviewUrl, WebviewWindowBuilder,
    WindowEvent,
};
use tauri_plugin_autostart::{MacosLauncher, ManagerExt};
use tauri_plugin_dialog::DialogExt;
use tauri_plugin_opener::OpenerExt;

const TRAY_ID: &str = "tray";
const ALERT_W: f64 = 480.0;
#[cfg(windows)]
const BROWSER_ARGS: &str = "--disable-features=msWebOOUI,msPdfOOUI,msSmartScreenProtection --autoplay-policy=no-user-gesture-required --disable-gpu";

#[derive(Serialize)]
struct Loaded {
    json: Option<String>,
    backup: Option<String>,
    legacy: bool,
    dir: String,
}

fn data_dir<R: Runtime>(app: &AppHandle<R>) -> PathBuf {
    match std::env::var("PR_DATA_DIR") {
        Ok(d) if !d.trim().is_empty() => PathBuf::from(d),
        _ => app.path().app_data_dir().unwrap_or_else(|_| PathBuf::from(".")),
    }
}

fn read_clean(p: &PathBuf) -> Option<String> {
    fs::read_to_string(p)
        .ok()
        .map(|s| s.trim_start_matches('\u{feff}').to_string())
        .filter(|s| !s.trim().is_empty())
}

// The old Windows (WPF) version kept its data here; imported once on first run.
#[cfg(windows)]
fn legacy_file() -> Option<PathBuf> {
    let a = std::env::var("APPDATA").ok()?;
    let p = PathBuf::from(a).join("PaymentReminder").join("data.json");
    if p.exists() {
        Some(p)
    } else {
        None
    }
}
#[cfg(not(windows))]
fn legacy_file() -> Option<PathBuf> {
    None
}

#[tauri::command]
fn load_data(app: AppHandle) -> Result<Loaded, String> {
    let dir = data_dir(&app);
    fs::create_dir_all(&dir).map_err(|e| e.to_string())?;
    let file = dir.join("data.json");
    let dir_s = dir.to_string_lossy().to_string();
    if file.exists() {
        return Ok(Loaded {
            json: read_clean(&file),
            backup: read_clean(&dir.join("data.json.bak")),
            legacy: false,
            dir: dir_s,
        });
    }
    if std::env::var("PR_DATA_DIR").is_err() {
        if let Some(l) = legacy_file() {
            return Ok(Loaded { json: read_clean(&l), backup: None, legacy: true, dir: dir_s });
        }
    }
    Ok(Loaded { json: None, backup: None, legacy: false, dir: dir_s })
}

#[tauri::command]
fn save_data(app: AppHandle, json: String) -> Result<(), String> {
    let dir = data_dir(&app);
    fs::create_dir_all(&dir).map_err(|e| e.to_string())?;
    let file = dir.join("data.json");
    let tmp = dir.join("data.json.tmp");
    fs::write(&tmp, json.as_bytes()).map_err(|e| e.to_string())?;
    if file.exists() {
        let _ = fs::copy(&file, dir.join("data.json.bak"));
    }
    fs::rename(&tmp, &file).map_err(|e| e.to_string())
}

#[tauri::command]
async fn pick_open(app: AppHandle, title: String, name: String, ext: Vec<String>) -> Option<String> {
    let exts: Vec<&str> = ext.iter().map(|s| s.as_str()).collect();
    app.dialog()
        .file()
        .set_title(title)
        .add_filter(name, &exts)
        .blocking_pick_file()
        .and_then(|p| p.into_path().ok())
        .map(|p| p.to_string_lossy().to_string())
}

#[tauri::command]
async fn pick_save(
    app: AppHandle,
    title: String,
    file_name: String,
    name: Option<String>,
    ext: Option<Vec<String>>,
) -> Option<String> {
    let name = name.unwrap_or_else(|| "JSON".into());
    let ext = ext.unwrap_or_else(|| vec!["json".into()]);
    let exts: Vec<&str> = ext.iter().map(|s| s.as_str()).collect();
    app.dialog()
        .file()
        .set_title(title)
        .set_file_name(file_name)
        .add_filter(name, &exts)
        .blocking_save_file()
        .and_then(|p| p.into_path().ok())
        .map(|p| p.to_string_lossy().to_string())
}

#[tauri::command]
fn read_text(path: String) -> Result<String, String> {
    fs::read_to_string(&path)
        .map(|s| s.trim_start_matches('\u{feff}').to_string())
        .map_err(|e| e.to_string())
}

#[tauri::command]
fn write_text(path: String, content: String) -> Result<(), String> {
    fs::write(&path, content.as_bytes()).map_err(|e| e.to_string())
}

#[tauri::command]
fn write_bytes(path: String, data: Vec<u8>) -> Result<(), String> {
    fs::write(&path, data).map_err(|e| e.to_string())
}

#[tauri::command]
fn open_path(app: AppHandle, path: String) -> Result<(), String> {
    app.opener().open_path(path, None::<&str>).map_err(|e| e.to_string())
}

#[tauri::command]
fn read_bytes(path: String) -> Result<tauri::ipc::Response, String> {
    fs::read(&path).map(tauri::ipc::Response::new).map_err(|e| e.to_string())
}

#[tauri::command]
fn open_dir(app: AppHandle) -> Result<(), String> {
    let dir = data_dir(&app);
    app.opener()
        .open_path(dir.to_string_lossy().to_string(), None::<&str>)
        .map_err(|e| e.to_string())
}

#[tauri::command]
fn autostart_get(app: AppHandle) -> bool {
    app.autolaunch().is_enabled().unwrap_or(false)
}

#[tauri::command]
fn autostart_set(app: AppHandle, on: bool) -> Result<(), String> {
    let m = app.autolaunch();
    let r = if on { m.enable() } else { m.disable() };
    r.map_err(|e| e.to_string())
}

fn show_main_window<R: Runtime>(app: &AppHandle<R>) {
    if let Some(w) = app.get_webview_window("main") {
        let _ = w.show();
        let _ = w.unminimize();
        let _ = w.set_focus();
    }
}

#[tauri::command]
fn show_main(app: AppHandle) {
    show_main_window(&app);
}

#[tauri::command]
fn main_visible(app: AppHandle) -> bool {
    app.get_webview_window("main")
        .and_then(|w| w.is_visible().ok())
        .unwrap_or(false)
}

#[tauri::command]
fn quit(app: AppHandle) {
    app.exit(0);
}

#[tauri::command]
fn set_title(app: AppHandle, title: String) {
    if let Some(w) = app.get_webview_window("main") {
        let _ = w.set_title(&title);
    }
}

fn build_menu<R: Runtime, M: Manager<R>>(app: &M, open: &str, add: &str, exit: &str) -> tauri::Result<Menu<R>> {
    let open_i = MenuItem::with_id(app, "open", open, true, None::<&str>)?;
    let add_i = MenuItem::with_id(app, "new", add, true, None::<&str>)?;
    let sep = PredefinedMenuItem::separator(app)?;
    let quit_i = MenuItem::with_id(app, "quit", exit, true, None::<&str>)?;
    Menu::with_items(app, &[&open_i, &add_i, &sep, &quit_i])
}

#[tauri::command]
fn update_tray(app: AppHandle, tooltip: String, open: String, add: String, exit: String) -> Result<(), String> {
    if let Some(tray) = app.tray_by_id(TRAY_ID) {
        let _ = tray.set_tooltip(Some(tooltip));
        let menu = build_menu(&app, &open, &add, &exit).map_err(|e| e.to_string())?;
        tray.set_menu(Some(menu)).map_err(|e| e.to_string())?;
    }
    Ok(())
}

// One small always-on-top window in the bottom corner holds all alert cards.
#[tauri::command]
async fn alerts_show(app: AppHandle, height: f64) -> Result<(), String> {
    let h = height.max(60.0).min(940.0);
    let w = match app.get_webview_window("alerts") {
        Some(w) => w,
        None => {
            let b = WebviewWindowBuilder::new(&app, "alerts", WebviewUrl::App("alert.html".into()));
            // must match the main window's args, or WebView2 refuses to share its environment
            #[cfg(windows)]
            let b = b.additional_browser_args(BROWSER_ARGS);
            b
            .title("Payment Reminder")
            .inner_size(ALERT_W, h)
            .decorations(false)
            .transparent(true)
            .always_on_top(true)
            .skip_taskbar(true)
            .resizable(false)
            .focused(false)
            .visible(false)
            .shadow(false)
            .build()
            .map_err(|e| e.to_string())?
        }
    };
    let _ = w.set_size(LogicalSize::new(ALERT_W, h));
    let monitor = w
        .primary_monitor()
        .ok()
        .flatten()
        .or_else(|| w.current_monitor().ok().flatten());
    if let Some(m) = monitor {
        let scale = m.scale_factor();
        let size = m.size();
        let pos = m.position();
        let wpx = (ALERT_W * scale) as i32;
        let hpx = (h * scale) as i32;
        let x = pos.x + size.width as i32 - wpx - (6.0 * scale) as i32;
        let y = pos.y + size.height as i32 - hpx - (52.0 * scale) as i32;
        let _ = w.set_position(PhysicalPosition::new(x, y));
    }
    let _ = w.show();
    let _ = w.set_always_on_top(true);
    Ok(())
}

#[tauri::command]
fn set_zoom(window: tauri::WebviewWindow, zoom: f64) -> Result<(), String> {
    window.set_zoom(zoom.clamp(0.5, 2.0)).map_err(|e| e.to_string())
}

#[tauri::command]
fn alerts_hide(app: AppHandle) {
    // close it fully so its WebView memory is freed; alerts_show builds a new one when needed
    if let Some(w) = app.get_webview_window("alerts") {
        let _ = w.destroy();
    }
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    let hidden = std::env::args().any(|a| a == "--tray");
    tauri::Builder::default()
        .plugin(tauri_plugin_single_instance::init(|app, _args, _cwd| {
            show_main_window(app);
        }))
        .plugin(tauri_plugin_autostart::init(MacosLauncher::LaunchAgent, Some(vec!["--tray"])))
        .plugin(tauri_plugin_dialog::init())
        .plugin(tauri_plugin_opener::init())
        .invoke_handler(tauri::generate_handler![
            load_data,
            save_data,
            pick_open,
            pick_save,
            read_text,
            write_text,
            write_bytes,
            open_path,
            read_bytes,
            open_dir,
            autostart_get,
            autostart_set,
            show_main,
            main_visible,
            quit,
            set_title,
            update_tray,
            alerts_show,
            alerts_hide,
            set_zoom
        ])
        .on_window_event(|window, event| {
            if window.label() == "main" {
                if let WindowEvent::CloseRequested { api, .. } = event {
                    // closing the window keeps the app running next to the clock
                    api.prevent_close();
                    let _ = window.hide();
                    let _ = window.emit("main-hidden", ());
                }
            }
        })
        .setup(move |app| {
            let menu = build_menu(app, "فتح مواعيد الدفع", "+ اشتراك جديد", "خروج")?;
            let mut tb = TrayIconBuilder::with_id(TRAY_ID)
                .tooltip("مواعيد الدفع")
                .menu(&menu)
                .menu_on_left_click(false)
                .on_menu_event(|app, event| match event.id().as_ref() {
                    "open" => show_main_window(app),
                    "new" => {
                        show_main_window(app);
                        let _ = app.emit("menu-new", ());
                    }
                    "quit" => app.exit(0),
                    _ => {}
                })
                .on_tray_icon_event(|tray, event| {
                    if let TrayIconEvent::Click {
                        button: MouseButton::Left,
                        button_state: MouseButtonState::Up,
                        ..
                    } = event
                    {
                        show_main_window(tray.app_handle());
                    }
                });
            if let Some(icon) = app.default_window_icon() {
                tb = tb.icon(icon.clone());
            }
            tb.build(app)?;

            // steady heartbeat for reminder checks (webview timers get throttled when hidden)
            let handle = app.handle().clone();
            std::thread::spawn(move || loop {
                std::thread::sleep(Duration::from_secs(15));
                let _ = handle.emit("tick", ());
            });

            if !hidden {
                if let Some(w) = app.get_webview_window("main") {
                    let _ = w.show();
                    let _ = w.set_focus();
                }
            }
            Ok(())
        })
        .run(tauri::generate_context!())
        .expect("error while running Payment Reminder");
}
