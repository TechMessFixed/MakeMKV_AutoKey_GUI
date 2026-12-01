import sys

import requests
from bs4 import BeautifulSoup
import winreg


KEY_URL = "https://forum.makemkv.com/forum/viewtopic.php?f=5&t=1053"
REQUEST_TIMEOUT_SECONDS = 15
MIN_KEY_LENGTH = 8
MAX_KEY_LENGTH = 512


def fetch_key():
    response = requests.get(KEY_URL, timeout=REQUEST_TIMEOUT_SECONDS)
    response.raise_for_status()

    soup = BeautifulSoup(response.content, "html.parser")
    key_block = soup.find("code")
    if key_block is None:
        raise ValueError("The MakeMKV forum page did not contain a key block.")

    key_value = key_block.get_text().strip()
    if not MIN_KEY_LENGTH <= len(key_value) <= MAX_KEY_LENGTH:
        raise ValueError("The key on the MakeMKV forum page had an unexpected length.")
    if any(character.isspace() for character in key_value):
        raise ValueError("The key on the MakeMKV forum page contained unexpected whitespace.")

    return key_value


def update_registry(key_value):
    # This write only happens after fetch_key has returned a validated candidate.
    with winreg.CreateKey(winreg.HKEY_CURRENT_USER, r"Software\MakeMKV") as key:
        winreg.SetValueEx(key, "app_Key", 0, winreg.REG_SZ, key_value)


def main():
    try:
        key_value = fetch_key()
        update_registry(key_value)
    except (requests.RequestException, OSError, ValueError) as error:
        print(f"MakeMKV key update failed: {error}", file=sys.stderr)
        return 1

    print("The MakeMKV key has been updated successfully.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
