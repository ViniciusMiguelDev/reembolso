function onLoad(executionContext) {
    var formContext = executionContext.getFormContext();
    var dataField = formContext.getAttribute("vi_datadasolicitacao");
    
    if (dataField && !dataField.getValue()) {
        dataField.setValue(new Date());
    }
}