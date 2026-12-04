const searchInput = document.getElementById("card-search");
if (searchInput) {
    const gameCards = document.querySelectorAll(".game-card");
    searchInput.addEventListener("input", function () {
        const searchText = searchInput.value.toLowerCase().trim();
        gameCards.forEach(function (gameCard) {
            const h3 = gameCard.querySelector("h3");
            if (!h3) return;
            const cardName = h3.textContent.toLowerCase();
            gameCard.style.display = cardName.includes(searchText) ? "block" : "none";
        });
    });
}