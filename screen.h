#pragma once
#include <map>
#include <string>
#include <vector>
#include "sciter-x.h"

class GameScreen {
    using Name = std::basic_string<WCHAR>;
    std::map<Name, std::vector<BYTE>> resources;

    static UINT SC_CALLBACK resourceRequest(LPSCITER_CALLBACK_NOTIFICATION notification, void* context) {
        if (notification->code != SC_LOAD_DATA) return 0;
        auto request = reinterpret_cast<LPSCN_LOAD_DATA>(notification);
        const Name uri(request->uri);
        const Name prefix(WSTR("this://creeps/"));
        if (uri.compare(0, prefix.size(), prefix) != 0) return LOAD_OK;
        auto& assets = static_cast<GameScreen*>(context)->resources;
        auto found = assets.find(uri.substr(prefix.size()));
        if (found == assets.end()) return LOAD_DISCARD;
        request->outData = found->second.data();
        request->outDataSize = static_cast<UINT>(found->second.size());
        return LOAD_OK;
    }

public:
    bool add(const std::string& name, const char* data, size_t size) {
        const auto dot = name.rfind('.');
        if (dot == std::string::npos) return false;
        const auto ext = name.substr(dot);
        if (ext != ".htm" && ext != ".css" && ext != ".png" && ext != ".svg") return false;
        resources.emplace(Name(name.begin(), name.end()), std::vector<BYTE>(data, data + size));
        return true;
    }

    bool open(HWINDOW window) {
        auto page = resources.find(WSTR("game.htm"));
        if (page == resources.end()) return false;
        SciterSetCallback(window, resourceRequest, this);
        return SciterLoadHtml(window, page->second.data(), static_cast<UINT>(page->second.size()),
                              WSTR("this://creeps/game.htm")) != 0;
    }
};
