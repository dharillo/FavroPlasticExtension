#!/usr/bin/env bash
#  Favro Plastic Extension
#  Copyright(C) 2026  David Harillo Sánchez
#
#  This program is free software: you can redistribute it and/or modify
#  it under the terms of the GNU Lesser General Public License as published
#  by the Free Software Foundation, either version 3 of the License, or
#  any later version.
#
#  This program is distributed in the hope that it will be useful,
#  but WITHOUT ANY WARRANTY; without even the implied warranty of
#  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
#  GNU Lesser General Public License for more details in the project root.
#
#  You should have received a copy of the GNU Lesser General Public License
#  along with this program. If not, see<https://www.gnu.org/licenses/>

# Installs (or removes) the Favro issue tracker extension in a Plastic SCM / Unity Version Control client.
set -euo pipefail

REPO="dharillo/FavroPlasticExtension"
PACKAGE_NAME="FavroPlasticExtension.tar.gz"
EXTENSION_FOLDER="favro"
EXTENSION_DLL="FavroPlasticExtension.dll"
REGISTRATION_NAME="Favro"
REGISTRATION_LINE="${REGISTRATION_NAME}=extensions/${EXTENSION_FOLDER}/${EXTENSION_DLL}"
CONF_FILE="customextensions.conf"

CLIENT_DIR="${PLASTIC_CLIENT_DIR:-}"
PACKAGE=""
VERSION=""
ACTION="install"
DRY_RUN=0
SUDO=""
TMP_DIR=""

usage() {
    cat <<EOF
Usage: install.sh [options]

Installs the Favro extension in the Plastic SCM / Unity Version Control client and registers it in
${CONF_FILE}. Run it again to update. Restart the client afterwards.

Options:
  --client-dir DIR   Folder of the client installation (the one that contains "extensions").
                     Also read from the PLASTIC_CLIENT_DIR environment variable.
                     Detected automatically when it is in a usual location.
  --package SRC      Install from a local ${PACKAGE_NAME} file or from a URL instead of the latest release.
  --version VERSION  Install a specific release (for example 1.2.0) instead of the latest one.
  --uninstall        Remove the extension and its registration. The settings stored in your user
                     folder are not touched.
  --dry-run          Show what would be done without changing anything.
  -h, --help         Show this help.
EOF
}

log() { printf '%s\n' "$*"; }
fail() { printf 'Error: %s\n' "$*" >&2; exit 1; }

cleanup() { [ -n "${TMP_DIR}" ] && rm -rf "${TMP_DIR}"; }
trap cleanup EXIT

parse_args() {
    while [ $# -gt 0 ]; do
        case "$1" in
            --client-dir) [ $# -ge 2 ] || fail "--client-dir needs a value"; CLIENT_DIR="$2"; shift 2 ;;
            --package) [ $# -ge 2 ] || fail "--package needs a value"; PACKAGE="$2"; shift 2 ;;
            --version) [ $# -ge 2 ] || fail "--version needs a value"; VERSION="${2#v}"; shift 2 ;;
            --uninstall) ACTION="uninstall"; shift ;;
            --dry-run) DRY_RUN=1; shift ;;
            -h|--help) usage; exit 0 ;;
            *) usage >&2; fail "unknown option: $1" ;;
        esac
    done
}

find_client_dir() {
    if [ -n "${CLIENT_DIR}" ]; then
        return
    fi
    local candidate
    for candidate in /opt/plasticscm5/client /opt/plasticscm/client /usr/lib/plasticscm5/client; do
        if [ -d "${candidate}/extensions" ]; then
            CLIENT_DIR="${candidate}"
            return
        fi
    done
    fail "could not find the Plastic SCM client. Pass its folder with --client-dir (it is the folder that contains \"extensions\", for example /opt/plasticscm5/client)."
}

check_client_dir() {
    [ -d "${CLIENT_DIR}" ] || fail "'${CLIENT_DIR}' is not a folder"
    [ -d "${CLIENT_DIR}/extensions" ] || fail "'${CLIENT_DIR}' does not look like a Plastic SCM client folder: it has no \"extensions\" subfolder"
}

# Use sudo only when the client folder is not writable by the current user.
setup_privileges() {
    local conf="${CLIENT_DIR}/${CONF_FILE}"
    if [ -w "${CLIENT_DIR}" ] && [ -w "${CLIENT_DIR}/extensions" ] && { [ ! -e "${conf}" ] || [ -w "${conf}" ]; }; then
        return
    fi
    if [ "$(id -u)" -eq 0 ]; then
        return
    fi
    command -v sudo >/dev/null 2>&1 || fail "'${CLIENT_DIR}' is not writable and sudo is not available. Run this script as a user that can write there."
    SUDO="sudo"
    if [ "${DRY_RUN}" -eq 0 ]; then
        log "Administrator rights are needed to write in ${CLIENT_DIR}."
        sudo -v
    fi
}

# Runs a command that changes the client folder (or only prints it with --dry-run).
change() {
    if [ "${DRY_RUN}" -eq 1 ]; then
        log "[dry-run] ${SUDO:+$SUDO }$*"
    else
        # shellcheck disable=SC2086
        ${SUDO} "$@"
    fi
}

download() {
    local url="$1" output="$2"
    if command -v curl >/dev/null 2>&1; then
        curl -fsSL --retry 3 -o "${output}" "${url}"
    elif command -v wget >/dev/null 2>&1; then
        wget -q -O "${output}" "${url}"
    else
        fail "curl or wget is needed to download the extension"
    fi
}

sha256_of() {
    if command -v sha256sum >/dev/null 2>&1; then
        sha256sum "$1" | cut -d' ' -f1
    elif command -v shasum >/dev/null 2>&1; then
        shasum -a 256 "$1" | cut -d' ' -f1
    else
        fail "sha256sum or shasum is needed to verify the download"
    fi
}

# FAVRO_DOWNLOAD_BASE_URL replaces the GitHub release location (for mirrors and for testing).
release_url() {
    if [ -n "${FAVRO_DOWNLOAD_BASE_URL:-}" ]; then
        printf '%s/%s' "${FAVRO_DOWNLOAD_BASE_URL%/}" "$1"
    elif [ -n "${VERSION}" ]; then
        printf 'https://github.com/%s/releases/download/v%s/%s' "${REPO}" "${VERSION}" "$1"
    else
        printf 'https://github.com/%s/releases/latest/download/%s' "${REPO}" "$1"
    fi
}

# Leaves the downloaded or local package in $TMP_DIR/package.tar.gz
fetch_package() {
    local target="${TMP_DIR}/package.tar.gz"
    case "${PACKAGE}" in
        "")
            log "Downloading the extension${VERSION:+ $VERSION}..."
            download "$(release_url "${PACKAGE_NAME}")" "${target}"
            download "$(release_url "${PACKAGE_NAME}.sha256")" "${TMP_DIR}/package.sha256"
            local expected actual
            expected="$(cut -d' ' -f1 < "${TMP_DIR}/package.sha256")"
            actual="$(sha256_of "${target}")"
            [ "${expected}" = "${actual}" ] || fail "the downloaded file does not match its checksum (expected ${expected}, got ${actual})"
            ;;
        http://*|https://*)
            log "Downloading ${PACKAGE}..."
            download "${PACKAGE}" "${target}"
            ;;
        *)
            [ -f "${PACKAGE}" ] || fail "package file '${PACKAGE}' not found"
            cp "${PACKAGE}" "${target}"
            ;;
    esac
}

extract_package() {
    local content="${TMP_DIR}/content"
    mkdir -p "${content}"
    tar -xzf "${TMP_DIR}/package.tar.gz" -C "${content}" || fail "the package is not a valid ${PACKAGE_NAME}"
    [ -f "${content}/${EXTENSION_DLL}" ] || fail "the package does not contain ${EXTENSION_DLL}"
}

install_files() {
    local destination="${CLIENT_DIR}/extensions/${EXTENSION_FOLDER}"
    log "Copying the extension to ${destination}"
    # Only the extension's own folder is replaced, so files from an older version do not linger.
    change rm -rf "${destination}"
    change mkdir -p "${destination}"
    change cp -R "${TMP_DIR}/content/." "${destination}/"
}

# Writes the registration file content without any previous Favro line, plus ours if $1 is "add".
registration_content() {
    local conf="${CLIENT_DIR}/${CONF_FILE}"
    if [ -f "${conf}" ]; then
        grep -v "^${REGISTRATION_NAME}=" "${conf}" || true
    fi
    if [ "$1" = "add" ]; then
        printf '%s\n' "${REGISTRATION_LINE}"
    fi
}

write_registration() {
    local conf="${CLIENT_DIR}/${CONF_FILE}" new="${TMP_DIR}/${CONF_FILE}"
    registration_content "$1" > "${new}"
    if [ -f "${conf}" ] && cmp -s "${conf}" "${new}"; then
        log "${CONF_FILE} is already up to date"
        return
    fi
    if [ -f "${conf}" ] && [ ! -f "${conf}.favro.bak" ]; then
        change cp -p "${conf}" "${conf}.favro.bak"
    fi
    if [ "${DRY_RUN}" -eq 1 ]; then
        log "[dry-run] write ${conf}:"
        sed 's/^/[dry-run]   /' "${new}"
    else
        # tee keeps the owner and mode of an existing file
        ${SUDO} tee "${conf}" < "${new}" > /dev/null
    fi
    if [ "$1" = "add" ]; then
        log "Registered the extension in ${conf}"
    else
        log "Removed the registration from ${conf}"
    fi
}

warn_if_client_running() {
    if command -v pgrep >/dev/null 2>&1 && pgrep -f 'linplasticx|plasticgui|plastic\.exe|PlasticSCM' >/dev/null 2>&1; then
        log "Note: the Plastic SCM client seems to be running. Close it completely and open it again to load the extension."
    fi
}

do_install() {
    TMP_DIR="$(mktemp -d)"
    fetch_package
    extract_package
    install_files
    write_registration add
    log ""
    log "Done. Restart the client and select \"Favro\" in Preferences > Issue trackers."
    warn_if_client_running
}

do_uninstall() {
    TMP_DIR="$(mktemp -d)"
    log "Removing the extension from ${CLIENT_DIR}"
    change rm -rf "${CLIENT_DIR}/extensions/${EXTENSION_FOLDER}"
    write_registration remove
    log "Done. The settings in your user folder (for example ~/.plastic4) were not touched."
    warn_if_client_running
}

main() {
    parse_args "$@"
    find_client_dir
    check_client_dir
    setup_privileges
    log "Plastic SCM client: ${CLIENT_DIR}"
    if [ "${ACTION}" = "uninstall" ]; then
        do_uninstall
    else
        do_install
    fi
}

main "$@"
